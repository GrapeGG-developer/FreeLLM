using System;
using System.Drawing;
using System.Text;

namespace FreeLLM.WayUI;

/// <summary>
/// Minimal VT100/xterm screen buffer for reading terminal output.
/// Handles printable text, CR/LF/BS/TAB, autowrap, SGR colors, and common CSI sequences.
/// Read-only — no input forwarding.
/// </summary>
internal sealed class TerminalBuffer
{
    public struct Cell { public char Ch; public Color Fg; public Color Bg; public bool Bold; }

    public int Cols { get; private set; }
    public int Rows { get; private set; }
    public int CursorX { get { lock (_sync) return _cx; } }
    public int CursorY { get { lock (_sync) return _cy; } }

    private Cell[,] _cells = new Cell[0, 0];
    private int _cx, _cy;
    private Color _fg = DefaultFg, _bg = DefaultBg;
    private bool _bold;
    private int _scrollTop, _scrollBottom;
    private bool _crPending;
    private int _savedCx, _savedCy;
    private readonly object _sync = new();

    private enum EscState { None, Esc, Csi, Osc, Str, OscEsc, StrEsc, Charset }
    private EscState _escState;
    private readonly StringBuilder _escBuf = new();
    private const int MaxEscapeLength = 4096;

    public static readonly Color DefaultFg = WayPalette.TermFg;
    public static readonly Color DefaultBg = WayPalette.TermBg;
    private static readonly Color[] Palette256 = BuildPalette();

    public TerminalBuffer(int cols, int rows)
    {
        Cols = Math.Max(2, cols);
        Rows = Math.Max(2, rows);
        Reset();
    }

    public void Reset()
    {
        lock (_sync)
        {
            _cells = new Cell[Rows, Cols];
            _cx = _cy = 0; _fg = DefaultFg; _bg = DefaultBg; _bold = false;
            _scrollTop = 0; _scrollBottom = Rows - 1;
            _crPending = false;
            _savedCx = _savedCy = 0;
            _escState = EscState.None;
            _escBuf.Clear();
            ClearAll();
        }
    }

    private void ClearAll()
    {
        var blank = new Cell { Ch = ' ', Fg = DefaultFg, Bg = DefaultBg };
        for (int y = 0; y < Rows; y++)
            for (int x = 0; x < Cols; x++)
                _cells[y, x] = blank;
    }

    public void Resize(int cols, int rows)
    {
        cols = Math.Max(2, cols); rows = Math.Max(2, rows);
        lock (_sync)
        {
            if (cols == Cols && rows == Rows) return;
            var old = _cells; int oldRows = Rows, oldCols = Cols;
            Cols = cols; Rows = rows;
            _cells = new Cell[Rows, Cols];
            var blank = new Cell { Ch = ' ', Fg = DefaultFg, Bg = DefaultBg };
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Cols; x++)
                    _cells[y, x] = blank;

            // Keep existing content anchored to the top-left corner. Never shift
            // rows around: shrinking/growing the window must not rearrange text.
            int copyRows = Math.Min(oldRows, Rows);
            int copyCols = Math.Min(oldCols, Cols);
            for (int y = 0; y < copyRows; y++)
                for (int x = 0; x < copyCols; x++)
                    _cells[y, x] = old[y, x];

            _cy = Clamp(_cy, 0, Rows - 1);
            _cx = Clamp(_cx, 0, Cols - 1);
            _savedCx = Clamp(_savedCx, 0, Cols - 1);
            _savedCy = Clamp(_savedCy, 0, Rows - 1);
            _scrollTop = 0; _scrollBottom = Rows - 1;
            _crPending = false;
        }
    }

    public void Feed(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        lock (_sync)
        {
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (_escState != EscState.None && StepEscape(c))
                    continue;
                ProcessChar(c);
            }
        }
    }

    // Returns true when the character was consumed by the escape parser.
    // Returns false when an incomplete/invalid sequence was aborted and the
    // character must still be processed as normal terminal input.
    private bool StepEscape(char c)
    {
        if (c == '\u001b')
        {
            _escState = EscState.Esc;
            _escBuf.Clear();
            return true;
        }

        switch (_escState)
        {
            case EscState.Esc:
                if (c < ' ')
                {
                    _escState = EscState.None;
                    return false;
                }
                if (c == '[') { _escState = EscState.Csi; _escBuf.Clear(); return true; }
                if (c == ']') { _escState = EscState.Osc; _escBuf.Clear(); return true; }
                if (c == 'P' || c == 'X' || c == '^' || c == '_') { _escState = EscState.Str; _escBuf.Clear(); return true; }
                if (c == '(' || c == ')' || c == '*' || c == '+' || c == '-' || c == '.' ||
                    c == '/' || c == '#' || c == ' ' || c == '%')
                {
                    _escState = EscState.Charset;
                    return true;
                }
                _escState = EscState.None;
                ApplySimpleEscape(c);
                return true;

            case EscState.Charset:
                _escState = EscState.None;
                if (c < ' ') return false;
                if (c == '[' || c == ']') { _escState = EscState.None; return true; }
                return true;

            case EscState.Csi:
                if (c < ' ')
                {
                    // Broken/truncated CSI: drop it and let the control char act.
                    _escState = EscState.None;
                    _escBuf.Clear();
                    return false;
                }
                _escBuf.Append(c);
                if (c >= '@' && c <= '~')
                {
                    _escState = EscState.None;
                    ApplyCsi(_escBuf.ToString());
                    _escBuf.Clear();
                    return true;
                }
                if (_escBuf.Length > MaxEscapeLength)
                {
                    _escState = EscState.None;
                    _escBuf.Clear();
                }
                return true;

            case EscState.Osc:
            case EscState.Str:
                if (_escState == EscState.Osc && c == '\u0007')
                {
                    _escState = EscState.None;
                    _escBuf.Clear();
                    return true;
                }
                if (c == '\u001b')
                {
                    _escState = _escState == EscState.Osc ? EscState.OscEsc : EscState.StrEsc;
                    return true;
                }
                if (c < ' ' && c != '\t')
                {
                    _escState = EscState.None;
                    _escBuf.Clear();
                    return false;
                }
                _escBuf.Append(c);
                if (_escBuf.Length > MaxEscapeLength)
                {
                    _escState = EscState.None;
                    _escBuf.Clear();
                }
                return true;

            case EscState.OscEsc:
            case EscState.StrEsc:
                if (c == '\\')
                {
                    _escState = EscState.None;
                    _escBuf.Clear();
                    return true;
                }
                // Not a string terminator: abort and reprocess this char normally
                // (or start a fresh escape if it is ESC).
                _escState = EscState.None;
                _escBuf.Clear();
                return c == '\u001b';
        }
        return false;
    }

    private void ProcessChar(char c)
    {
        switch (c)
        {
            case '\u001b':
                _escState = EscState.Esc;
                _escBuf.Clear();
                break;
            case '\r':
                _cx = 0;
                _crPending = true;
                break;
            case '\n':
                // Newline = CR+LF. Plain "\n" output must start on column 0;
                // ANSI CR-LF ("\r\n") does not erase the line.
                _crPending = false;
                _cx = 0;
                LineFeed();
                break;
            case '\b':
                _crPending = false;
                if (_cx > 0) _cx--;
                break;
            case '\t':
                if (_crPending) { ClearToEndOfLine(_cy, _cx); _crPending = false; }
                _cx = Math.Min(Cols - 1, (_cx / 8 + 1) * 8);
                break;
            case '\u0007':
                break;
            default:
                if (c < ' ' || c == '\u007f') break;
                Put(c);
                break;
        }
    }

    private void ApplySimpleEscape(char c)
    {
        switch (c)
        {
            case '7':
                _savedCx = _cx; _savedCy = _cy;
                break;
            case '8':
                _cx = Clamp(_savedCx, 0, Cols - 1);
                _cy = Clamp(_savedCy, 0, Rows - 1);
                _crPending = false;
                break;
            case 'c':
                _cx = _cy = 0;
                _crPending = false;
                break;
        }
    }

    private void Put(char c)
    {
        if (_crPending)
        {
            // Overwriting a line after CR: wipe everything from the new cursor
            // position to the end so tails of a previously longer line vanish.
            ClearToEndOfLine(_cy, _cx);
            _crPending = false;
        }
        if (_cx >= Cols)
        {
            _cx = 0;
            LineFeed();
        }
        if (_cy < 0) _cy = 0; else if (_cy >= Rows) _cy = Rows - 1;
        _cells[_cy, _cx] = new Cell { Ch = c, Fg = _fg, Bg = _bg, Bold = _bold };
        _cx++;
    }

    private void LineFeed()
    {
        if (_cy == _scrollBottom) ScrollUp();
        else if (_cy < Rows - 1) _cy++;
    }

    private void ScrollUp()
    {
        for (int y = _scrollTop; y < _scrollBottom; y++)
            for (int x = 0; x < Cols; x++)
                _cells[y, x] = _cells[y + 1, x];
        var blank = new Cell { Ch = ' ', Fg = _fg, Bg = _bg };
        for (int x = 0; x < Cols; x++)
            _cells[_scrollBottom, x] = blank;
    }

    private void ApplyCsi(string seq)
    {
        if (seq.Length == 0) return;
        char final = seq[seq.Length - 1];
        string body = seq.Substring(0, seq.Length - 1);
        bool priv = body.StartsWith("?") || body.StartsWith(">") || body.StartsWith("!");
        if (priv) body = body.Substring(1);
        var p = ParseParams(body);
        switch (final)
        {
            case 'm':
                ApplySgr(p);
                break;
            case 'H': case 'f':
                _cy = Clamp(P(p, 0, 1) - 1, 0, Rows - 1);
                _cx = Clamp(P(p, 1, 1) - 1, 0, Cols - 1);
                _crPending = false;
                break;
            case 'A':
                _cy = Clamp(_cy - P(p, 0, 1), 0, Rows - 1);
                _crPending = false;
                break;
            case 'B':
                _cy = Clamp(_cy + P(p, 0, 1), 0, Rows - 1);
                _crPending = false;
                break;
            case 'C':
                _cx = Clamp(_cx + P(p, 0, 1), 0, Cols - 1);
                _crPending = false;
                break;
            case 'D':
                _cx = Clamp(_cx - P(p, 0, 1), 0, Cols - 1);
                _crPending = false;
                break;
            case 'E':
                _cy = Clamp(_cy + P(p, 0, 1), 0, Rows - 1);
                _cx = 0; _crPending = false;
                break;
            case 'F':
                _cy = Clamp(_cy - P(p, 0, 1), 0, Rows - 1);
                _cx = 0; _crPending = false;
                break;
            case 'G': case '`':
                _cx = Clamp(P(p, 0, 1) - 1, 0, Cols - 1);
                _crPending = false;
                break;
            case 'd':
                _cy = Clamp(P(p, 0, 1) - 1, 0, Rows - 1);
                _crPending = false;
                break;
            case 'J':
                EraseInDisplay(P(p, 0, 0));
                break;
            case 'K':
                EraseInLine(P(p, 0, 0));
                break;
            case 'X':
                EraseChars(P(p, 0, 1));
                break;
            case 'P':
                DeleteChars(P(p, 0, 1));
                break;
            case '@':
                InsertChars(P(p, 0, 1));
                break;
            case 'L':
                InsertLines(P(p, 0, 1));
                break;
            case 'M':
                DeleteLines(P(p, 0, 1));
                break;
            case 'S':
                ScrollUpRegion(P(p, 0, 1));
                break;
            case 'T':
                ScrollDownRegion(P(p, 0, 1));
                break;
            case 's':
                _savedCx = _cx; _savedCy = _cy;
                break;
            case 'u':
                _cx = Clamp(_savedCx, 0, Cols - 1);
                _cy = Clamp(_savedCy, 0, Rows - 1);
                _crPending = false;
                break;
            case 'r':
                _scrollTop = Clamp(P(p, 0, 1) - 1, 0, Rows - 1);
                _scrollBottom = Clamp(P(p, 1, Rows) - 1, _scrollTop, Rows - 1);
                _cx = 0; _cy = _scrollTop; _crPending = false;
                break;
            case 'h':
                if (priv && (body == "1049" || body == "47" || body == "1047"))
                {
                    ClearAll(); _cx = _cy = 0; _crPending = false;
                }
                break;
            case 'l':
                if (priv && (body == "1049" || body == "47" || body == "1047"))
                {
                    ClearAll(); _crPending = false;
                }
                break;
        }
    }

    private static int[] ParseParams(string b)
    {
        if (string.IsNullOrEmpty(b)) return Array.Empty<int>();
        var parts = b.Split(';'); var r = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++) int.TryParse(parts[i], out r[i]);
        return r;
    }
    private static int P(int[] p, int i, int d) => i >= p.Length ? d : (p[i] == 0 ? d : p[i]);
    private static int Clamp(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);

    private void ApplySgr(int[] p)
    {
        if (p.Length == 0) { _fg = DefaultFg; _bg = DefaultBg; _bold = false; return; }
        for (int i = 0; i < p.Length; i++)
        {
            int n = p[i];
            switch (n)
            {
                case 0: _fg = DefaultFg; _bg = DefaultBg; _bold = false; break;
                case 1: _bold = true; break; case 22: _bold = false; break;
                case 30: case 31: case 32: case 33: case 34: case 35: case 36: case 37: _fg = Ansi16(n - 30, false); break;
                case 39: _fg = DefaultFg; break;
                case 40: case 41: case 42: case 43: case 44: case 45: case 46: case 47: _bg = Ansi16(n - 40, true); break;
                case 49: _bg = DefaultBg; break;
                case 90: case 91: case 92: case 93: case 94: case 95: case 96: case 97: _fg = Ansi16(n - 90, true); break;
                case 100: case 101: case 102: case 103: case 104: case 105: case 106: case 107: _bg = Ansi16(n - 100, true); break;
                case 38: case 48:
                    {
                        bool fg = n == 38;
                        if (i + 2 < p.Length && p[i + 1] == 5)
                        {
                            var c = Palette256[Clamp(p[i + 2], 0, 255)];
                            if (fg) _fg = c; else _bg = c;
                            i += 2;
                        }
                        else if (i + 4 < p.Length && p[i + 1] == 2)
                        {
                            var c = Color.FromArgb(Clamp(p[i + 2], 0, 255), Clamp(p[i + 3], 0, 255), Clamp(p[i + 4], 0, 255));
                            if (fg) _fg = c; else _bg = c;
                            i += 4;
                        }
                        break;
                    }
            }
        }
    }
    private static Color Ansi16(int idx, bool bright) { int i = bright ? idx + 8 : idx; return Palette256[Clamp(i, 0, 15)]; }

    private void ClearToEndOfLine(int y, int from)
    {
        if (y < 0 || y >= Rows) return;
        var blank = new Cell { Ch = ' ', Fg = _fg, Bg = _bg };
        for (int x = Math.Max(0, from); x < Cols; x++) _cells[y, x] = blank;
    }

    private void EraseInLine(int mode)
    {
        _crPending = false;
        int from, to;
        if (mode == 2) { from = 0; to = Cols - 1; }
        else if (mode == 1) { from = 0; to = _cx; }
        else { from = _cx; to = Cols - 1; }
        var blank = new Cell { Ch = ' ', Fg = _fg, Bg = _bg };
        for (int x = Math.Max(0, from); x <= to && x < Cols; x++) _cells[_cy, x] = blank;
    }

    private void EraseInDisplay(int mode)
    {
        _crPending = false;
        var blank = new Cell { Ch = ' ', Fg = _fg, Bg = _bg };
        if (mode == 2 || mode == 3) { ClearAll(); return; }
        if (mode == 0)
        {
            EraseInLine(0);
            for (int y = _cy + 1; y < Rows; y++)
                for (int x = 0; x < Cols; x++) _cells[y, x] = blank;
        }
        else if (mode == 1)
        {
            EraseInLine(1);
            for (int y = 0; y < _cy; y++)
                for (int x = 0; x < Cols; x++) _cells[y, x] = blank;
        }
    }

    private void EraseChars(int count)
    {
        if (count < 1) count = 1;
        var blank = new Cell { Ch = ' ', Fg = _fg, Bg = _bg };
        for (int x = _cx; x < Cols && x < _cx + count; x++) _cells[_cy, x] = blank;
    }

    private void DeleteChars(int count)
    {
        if (count < 1) count = 1;
        int n = Math.Min(count, Cols - _cx);
        for (int x = _cx; x + n < Cols; x++) _cells[_cy, x] = _cells[_cy, x + n];
        var blank = new Cell { Ch = ' ', Fg = _fg, Bg = _bg };
        for (int x = Math.Max(_cx, Cols - n); x < Cols; x++) _cells[_cy, x] = blank;
    }

    private void InsertChars(int count)
    {
        if (count < 1) count = 1;
        int n = Math.Min(count, Cols - _cx);
        for (int x = Cols - 1; x >= _cx + n; x--) _cells[_cy, x] = _cells[_cy, x - n];
        var blank = new Cell { Ch = ' ', Fg = _fg, Bg = _bg };
        for (int x = _cx; x < _cx + n && x < Cols; x++) _cells[_cy, x] = blank;
    }

    private void InsertLines(int count)
    {
        if (_cy < _scrollTop || _cy > _scrollBottom) return;
        if (count < 1) count = 1;
        int n = Math.Min(count, _scrollBottom - _cy + 1);
        for (int y = _scrollBottom; y >= _cy + n; y--)
            for (int x = 0; x < Cols; x++) _cells[y, x] = _cells[y - n, x];
        var blank = new Cell { Ch = ' ', Fg = _fg, Bg = _bg };
        for (int y = _cy; y < _cy + n; y++)
            for (int x = 0; x < Cols; x++) _cells[y, x] = blank;
    }

    private void DeleteLines(int count)
    {
        if (_cy < _scrollTop || _cy > _scrollBottom) return;
        if (count < 1) count = 1;
        int n = Math.Min(count, _scrollBottom - _cy + 1);
        for (int y = _cy; y + n <= _scrollBottom; y++)
            for (int x = 0; x < Cols; x++) _cells[y, x] = _cells[y + n, x];
        var blank = new Cell { Ch = ' ', Fg = _fg, Bg = _bg };
        for (int y = _scrollBottom - n + 1; y <= _scrollBottom; y++)
            for (int x = 0; x < Cols; x++) _cells[y, x] = blank;
    }

    private void ScrollUpRegion(int count)
    {
        if (count < 1) count = 1;
        for (int k = 0; k < count; k++) ScrollUp();
    }

    private void ScrollDownRegion(int count)
    {
        if (count < 1) count = 1;
        int n = Math.Min(count, _scrollBottom - _scrollTop + 1);
        for (int y = _scrollBottom; y >= _scrollTop + n; y--)
            for (int x = 0; x < Cols; x++) _cells[y, x] = _cells[y - n, x];
        var blank = new Cell { Ch = ' ', Fg = _fg, Bg = _bg };
        for (int y = _scrollTop; y < _scrollTop + n; y++)
            for (int x = 0; x < Cols; x++) _cells[y, x] = blank;
    }

    public Cell[] GetRow(int y)
    {
        lock (_sync)
        {
            var r = new Cell[Cols];
            y = Clamp(y, 0, Rows - 1);
            for (int x = 0; x < Cols; x++) r[x] = _cells[y, x];
            return r;
        }
    }

    /// <summary>Return a row as text (control/empty cells become spaces). Handy for tests.</summary>
    public string GetRowText(int y)
    {
        lock (_sync)
        {
            y = Clamp(y, 0, Rows - 1);
            var sb = new StringBuilder(Cols);
            for (int x = 0; x < Cols; x++)
            {
                char ch = _cells[y, x].Ch;
                sb.Append(ch == '\0' ? ' ' : ch);
            }
            return sb.ToString();
        }
    }

    /// <summary>Copy the visible buffer into a reusable destination array under one lock.</summary>
    public void CopyTo(Cell[,] dst, int rows, int cols)
    {
        lock (_sync)
        {
            int rmax = Math.Min(rows, Math.Min(Rows, dst.GetLength(0)));
            int cmax = Math.Min(cols, Math.Min(Cols, dst.GetLength(1)));
            for (int y = 0; y < rmax; y++)
                for (int x = 0; x < cmax; x++)
                    dst[y, x] = _cells[y, x];
        }
    }

    private static Color[] BuildPalette()
    {
        var pal = new Color[256];
        pal[0] = Color.FromArgb(28, 32, 38); pal[1] = Color.FromArgb(224, 108, 117); pal[2] = Color.FromArgb(152, 195, 121); pal[3] = Color.FromArgb(229, 192, 123);
        pal[4] = Color.FromArgb(97, 175, 239); pal[5] = Color.FromArgb(198, 120, 221); pal[6] = Color.FromArgb(86, 182, 194); pal[7] = Color.FromArgb(200, 206, 214);
        pal[8] = Color.FromArgb(92, 99, 112); pal[9] = Color.FromArgb(255, 130, 140); pal[10] = Color.FromArgb(180, 220, 150); pal[11] = Color.FromArgb(250, 220, 150);
        pal[12] = Color.FromArgb(130, 200, 255); pal[13] = Color.FromArgb(225, 150, 240); pal[14] = Color.FromArgb(120, 210, 220); pal[15] = Color.FromArgb(240, 244, 250);
        int[] s = { 0, 95, 135, 175, 215, 255 };
        for (int r = 0; r < 6; r++) for (int g = 0; g < 6; g++) for (int b = 0; b < 6; b++) pal[16 + r * 36 + g * 6 + b] = Color.FromArgb(s[r], s[g], s[b]);
        for (int i = 0; i < 24; i++) { int v = 8 + i * 10; pal[232 + i] = Color.FromArgb(v, v, v); }
        return pal;
    }
}
