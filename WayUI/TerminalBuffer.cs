using System;
using System.Drawing;
using System.Text;

namespace FreeLLM.WayUI;

/// <summary>
/// Minimal VT100/xterm screen buffer for reading terminal output.
/// Handles printable text, CR/LF/BS/TAB, SGR colors, and common CSI sequences.
/// Read-only вЂ” no input forwarding.
/// </summary>
internal sealed class TerminalBuffer
{
    public struct Cell { public char Ch; public Color Fg; public Color Bg; public bool Bold; }

    public int Cols { get; private set; }
    public int Rows { get; private set; }

    private Cell[,] _cells = new Cell[0, 0];
    private int _cx, _cy;
    private Color _fg = DefaultFg, _bg = DefaultBg;
    private bool _bold;
    private int _scrollTop, _scrollBottom;
    private readonly StringBuilder _pending = new();
    private readonly object _sync = new();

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
            ClearAll();
        }
    }

    private void ClearAll()
    {
        for (int y = 0; y < Rows; y++)
            for (int x = 0; x < Cols; x++)
                _cells[y, x] = new Cell { Ch = ' ', Fg = _fg, Bg = _bg };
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
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Cols; x++)
                    _cells[y, x] = new Cell { Ch = ' ', Fg = DefaultFg, Bg = DefaultBg };
            int copyRows = Math.Min(oldRows, rows);
            int shiftY = Math.Max(0, oldRows - rows);
            for (int y = 0; y < copyRows; y++)
            {
                int srcY = y + shiftY;
                if (srcY >= oldRows) break;
                for (int x = 0; x < Math.Min(oldCols, cols); x++)
                    _cells[y, x] = old[srcY, x];
            }
            _cy = Math.Max(0, Math.Min(_cy - shiftY, Rows - 1));
            _cx = Math.Min(_cx, Cols - 1);
            _scrollTop = 0; _scrollBottom = Rows - 1;
        }
    }

    public void Feed(string text)
    {
        lock (_sync)
        {
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (_pending.Length > 0)
                {
                    _pending.Append(c);
                    var seq = _pending.ToString();
                    if (IsComplete(seq)) { _pending.Clear(); ApplyEscape(seq); }
                    else if (seq.Length > 64) _pending.Clear();
                    continue;
                }
                switch (c)
                {
                    case '\u001b': _pending.Append(c); break;
                    case '\r': _cx = 0; break;
                    case '\n': LineFeed(); break;
                    case '\b': if (_cx > 0) _cx--; break;
                    case '\t': _cx = Math.Min(Cols - 1, (_cx / 8 + 1) * 8); break;
                    case '\u0007': break;
                    default:
                        if (c < ' ') break;
                        Put(c); break;
                }
            }
        }
    }

    private static bool IsComplete(string s)
    {
        if (s.Length < 2) return false;
        char kind = s[1];
        if (kind == '[') { if (s.Length < 3) return false; char last = s[s.Length - 1]; return last >= '@' && last <= '~'; }
        if (kind == ']') return s.EndsWith("\a") || s.EndsWith("\u001b\\");
        return s.Length >= 3;
    }

    private void Put(char c)
    {
        if (_cx >= Cols) { _cx = 0; LineFeed(); }
        _cells[_cy, _cx] = new Cell { Ch = c, Fg = _fg, Bg = _bg, Bold = _bold };
        _cx++;
    }

    private void LineFeed() { if (_cy == _scrollBottom) ScrollUp(); else if (_cy < Rows - 1) _cy++; }

    private void ScrollUp()
    {
        for (int y = _scrollTop; y < _scrollBottom; y++)
            for (int x = 0; x < Cols; x++)
                _cells[y, x] = _cells[y + 1, x];
        for (int x = 0; x < Cols; x++)
            _cells[_scrollBottom, x] = new Cell { Ch = ' ', Fg = _fg, Bg = _bg };
    }

    private void ApplyEscape(string seq)
    {
        if (seq.Length < 2) return;
        if (seq[1] == ']') return;
        if (seq[1] != '[') return;
        char final = seq[seq.Length - 1];
        string body = seq.Substring(2, seq.Length - 3);
        bool priv = body.StartsWith("?");
        if (priv) body = body.Substring(1);
        var p = ParseParams(body);
        switch (final)
        {
            case 'm': ApplySgr(p); break;
            case 'H': case 'f': _cy = Clamp(P(p,0,1)-1,0,Rows-1); _cx = Clamp(P(p,1,1)-1,0,Cols-1); break;
            case 'A': _cy = Clamp(_cy-P(p,0,1),0,Rows-1); break;
            case 'B': _cy = Clamp(_cy+P(p,0,1),0,Rows-1); break;
            case 'C': _cx = Clamp(_cx+P(p,0,1),0,Cols-1); break;
            case 'D': _cx = Clamp(_cx-P(p,0,1),0,Cols-1); break;
            case 'G': _cx = Clamp(P(p,0,1)-1,0,Cols-1); break;
            case 'd': _cy = Clamp(P(p,0,1)-1,0,Rows-1); break;
            case 'J': EraseInDisplay(P(p,0,0)); break;
            case 'K': EraseInLine(P(p,0,0)); break;
            case 'r': _scrollTop=Clamp(P(p,0,1)-1,0,Rows-1); _scrollBottom=Clamp(P(p,1,Rows)-1,_scrollTop,Rows-1); _cx=0; _cy=_scrollTop; break;
            case 'h': if(priv&&body=="1049"){ClearAll();_cx=_cy=0;} break;
            case 'l': if(priv&&body=="1049")ClearAll(); break;
        }
    }

    private static int[] ParseParams(string b)
    {
        if(string.IsNullOrEmpty(b))return Array.Empty<int>();
        var parts=b.Split(';'); var r=new int[parts.Length];
        for(int i=0;i<parts.Length;i++)int.TryParse(parts[i],out r[i]);
        return r;
    }
    private static int P(int[]p,int i,int d)=>i>=p.Length?d:(p[i]==0?d:p[i]);
    private static int Clamp(int v,int lo,int hi)=>v<lo?lo:(v>hi?hi:v);

    private void ApplySgr(int[] p)
    {
        if(p.Length==0){_fg=DefaultFg;_bg=DefaultBg;_bold=false;return;}
        for(int i=0;i<p.Length;i++){int n=p[i];
            switch(n){
                case 0:_fg=DefaultFg;_bg=DefaultBg;_bold=false;break;
                case 1:_bold=true;break; case 22:_bold=false;break;
                case 30:case 31:case 32:case 33:case 34:case 35:case 36:case 37:_fg=Ansi16(n-30,false);break;
                case 39:_fg=DefaultFg;break;
                case 40:case 41:case 42:case 43:case 44:case 45:case 46:case 47:_bg=Ansi16(n-40,true);break;
                case 49:_bg=DefaultBg;break;
                case 90:case 91:case 92:case 93:case 94:case 95:case 96:case 97:_fg=Ansi16(n-90,true);break;
                case 100:case 101:case 102:case 103:case 104:case 105:case 106:case 107:_bg=Ansi16(n-100,true);break;
                case 38:case 48:{bool fg=n==38;
                    if(i+2<p.Length&&p[i+1]==5){var c=Palette256[Clamp(p[i+2],0,255)];if(fg)_fg=c;else _bg=c;i+=2;}
                    else if(i+4<p.Length&&p[i+1]==2){var c=Color.FromArgb(Clamp(p[i+2],0,255),Clamp(p[i+3],0,255),Clamp(p[i+4],0,255));if(fg)_fg=c;else _bg=c;i+=4;}
                    break;}
            }
        }
    }
    private static Color Ansi16(int idx,bool bright){int i=bright?idx+8:idx;return Palette256[Clamp(i,0,15)];}

    private void EraseInLine(int mode)
    {
        int from=mode==0?_cx:0;int to=mode==1?_cx:Cols-1;
        if(mode==2){from=0;to=Cols-1;}
        for(int x=from;x<=to&&x<Cols;x++)_cells[_cy,x]=new Cell{Ch=' ',Fg=_fg,Bg=_bg};
    }
    private void EraseInDisplay(int mode)
    {
        if(mode==2){ClearAll();return;}
        if(mode==0){EraseInLine(0);for(int y=_cy+1;y<Rows;y++)for(int x=0;x<Cols;x++)_cells[y,x]=new Cell{Ch=' ',Fg=_fg,Bg=_bg};}
        else if(mode==1){EraseInLine(1);for(int y=0;y<_cy;y++)for(int x=0;x<Cols;x++)_cells[y,x]=new Cell{Ch=' ',Fg=_fg,Bg=_bg};}
    }

    public Cell[] GetRow(int y)
    {
        lock(_sync){var r=new Cell[Cols];for(int x=0;x<Cols;x++)r[x]=_cells[y,x];return r;}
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
        var pal=new Color[256];
        pal[0]=Color.FromArgb(28,32,38);pal[1]=Color.FromArgb(224,108,117);pal[2]=Color.FromArgb(152,195,121);pal[3]=Color.FromArgb(229,192,123);
        pal[4]=Color.FromArgb(97,175,239);pal[5]=Color.FromArgb(198,120,221);pal[6]=Color.FromArgb(86,182,194);pal[7]=Color.FromArgb(200,206,214);
        pal[8]=Color.FromArgb(92,99,112);pal[9]=Color.FromArgb(255,130,140);pal[10]=Color.FromArgb(180,220,150);pal[11]=Color.FromArgb(250,220,150);
        pal[12]=Color.FromArgb(130,200,255);pal[13]=Color.FromArgb(225,150,240);pal[14]=Color.FromArgb(120,210,220);pal[15]=Color.FromArgb(240,244,250);
        int[]s={0,95,135,175,215,255};
        for(int r=0;r<6;r++)for(int g=0;g<6;g++)for(int b=0;b<6;b++)pal[16+r*36+g*6+b]=Color.FromArgb(s[r],s[g],s[b]);
        for(int i=0;i<24;i++){int v=8+i*10;pal[232+i]=Color.FromArgb(v,v,v);}
        return pal;
    }
}

