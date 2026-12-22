using System.Drawing;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Content host: shows the selected category page filling the full area
/// under the caption bar. Page switches are animated smoothly (slide-in).
/// </summary>
internal sealed class MetroContentHost : Control
{
    private readonly BufferedPanel _pageArea;
    private readonly List<Control> _pages = new();
    private readonly List<string> _categories = new();

    private int _activeIndex = -1;
    private int _animFromX;
    private int _animTargetX;
    private int _animElapsed;
    private int _animDuration = 180;
    private readonly System.Windows.Forms.Timer _animTimer;

    /// <summary>Raised with category name when a page is shown.</summary>
    public event Action<string?>? CategoryChanged;

    public MetroContentHost()
    {
        BackColor = WayPalette.Surface;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);

        _pageArea = new BufferedPanel
        {
            Dock = DockStyle.Fill,
            BackColor = WayPalette.Surface,
            Visible = false,
        };

        Controls.Add(_pageArea);

        _animTimer = new System.Windows.Forms.Timer { Interval = 15 };
        _animTimer.Tick += OnAnimationTick;
        _pageArea.Resize += (s, e) =>
        {
            if (_animTimer.Enabled && _activeIndex >= 0 && _activeIndex < _pages.Count)
                UpdateAnimatingBounds();
        };
    }

    public void AddPage(string category, Control page)
    {
        if (page == null) return;
        _pages.Add(page);
        _categories.Add(category);

        page.Dock = DockStyle.Fill;
        page.Visible = false;
        _pageArea.Controls.Add(page);
    }

    public bool ShowCategory(string category)
    {
        int idx = _categories.FindIndex(c =>
            string.Equals(c, category, StringComparison.OrdinalIgnoreCase));
        if (idx < 0) return false;
        ShowPage(idx);
        return true;
    }

    public void ShowContent(Control content)
    {
        int idx = _pages.IndexOf(content);
        if (idx >= 0)
        {
            ShowPage(idx);
        }
        else if (content != null && !_pageArea.Controls.Contains(content))
        {
            // Ad-hoc content (for example from custom callers).
            _pages.Add(content);
            _categories.Add(string.Empty);
            content.Dock = DockStyle.Fill;
            _pageArea.Controls.Add(content);
            ShowPage(_pages.Count - 1);
        }
    }

    private void ShowPage(int index)
    {
        if (index < 0 || index >= _pages.Count) return;
        if (index == _activeIndex && _pageArea.Visible)
        {
            RaiseCategory(index);
            return;
        }

        int previous = _activeIndex;
        _animTimer.Stop();
        _pageArea.SuspendLayout();
        foreach (var p in _pages)
        {
            p.Visible = false;
            p.Dock = DockStyle.Fill;
        }

        _activeIndex = index;
        var page = _pages[index];

        _pageArea.Visible = true;
        _pageArea.BringToFront();

        page.Visible = true;
        page.BringToFront();

        // Direction: sliding from the right when moving forward, left when back.
        int direction = previous < 0 || index > previous ? 1 : -1;
        _animFromX = direction * 40;
        _animTargetX = 0;
        _animElapsed = 0;

        page.Dock = DockStyle.None;
        page.Location = new Point(_animFromX, 0);
        page.Size = _pageArea.ClientSize;
        _pageArea.ResumeLayout(true);

        _animTimer.Start();
        RaiseCategory(index);
    }

    private void RaiseCategory(int index)
    {
        var name = index >= 0 && index < _categories.Count && !string.IsNullOrEmpty(_categories[index])
            ? _categories[index]
            : null;
        CategoryChanged?.Invoke(name);
    }

    private void OnAnimationTick(object? sender, EventArgs e)
    {
        if (_activeIndex < 0 || _activeIndex >= _pages.Count)
        {
            _animTimer.Stop();
            return;
        }
        _animElapsed += _animTimer.Interval;
        double t = Math.Clamp((double)_animElapsed / _animDuration, 0, 1);
        // Ease-out cubic for a smooth fast-then-settle slide.
        double eased = 1 - Math.Pow(1 - t, 3);
        int x = (int)Math.Round(_animFromX + (_animTargetX - _animFromX) * eased);

        var page = _pages[_activeIndex];
        page.Location = new Point(x, 0);

        if (t >= 1)
        {
            _animTimer.Stop();
            page.Dock = DockStyle.Fill;
        }
    }

    private void UpdateAnimatingBounds()
    {
        if (_activeIndex < 0 || _activeIndex >= _pages.Count) return;
        var page = _pages[_activeIndex];
        if (page.Dock == DockStyle.None)
        {
            page.Size = _pageArea.ClientSize;
            page.Location = new Point(page.Left, 0);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _animTimer.Stop();
            _animTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}

/// <summary>Panel with double buffering enabled to avoid flicker during slide animation.</summary>
internal sealed class BufferedPanel : Panel
{
    public BufferedPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint, true);
    }
}
