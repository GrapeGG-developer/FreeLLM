using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Content host: shows the selected category page filling the full area
/// under the caption bar.
///
/// Every page is a non-docked child kept at the full content rectangle. Only
/// the active page is visible. A page switch may slide the incoming page in
/// horizontally, but its size never changes during the animation; Dock is
/// never toggled, and any in-flight animation is settled to the exact final
/// bounds on interruption, resize, or when the form/host is hidden.
/// </summary>
internal sealed class MetroContentHost : Control
{
    private const int AnimDurationMs = 180;
    private const int SlideDistance = 32;

    private readonly BufferedPanel _pageArea;
    private readonly List<Control> _pages = new();
    private readonly List<string> _categories = new();
    private readonly System.Windows.Forms.Timer _animTimer;
    private readonly Stopwatch _animClock = new();

    private Form? _hookedForm;
    private int _activeIndex = -1;
    private int _animFromX;
    private bool _animating;

    /// <summary>Raised with category name when a page is shown.</summary>
    public event Action<string?>? CategoryChanged;

    public MetroContentHost()
    {
        BackColor = WayPalette.Surface;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);

        _pageArea = new BufferedPanel
        {
            Dock = DockStyle.Fill,
            BackColor = WayPalette.Surface,
        };

        Controls.Add(_pageArea);

        _animTimer = new System.Windows.Forms.Timer { Interval = 15 };
        _animTimer.Tick += OnAnimationTick;

        _pageArea.Resize += (s, e) => SyncAllPageBounds();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        HookFormVisibility();
    }

    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        HookFormVisibility();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible)
            FinishAnimation();
        else
            SyncAllPageBounds();
    }

    private void HookFormVisibility()
    {
        var form = FindForm();
        if (ReferenceEquals(form, _hookedForm)) return;

        if (_hookedForm != null)
            _hookedForm.VisibleChanged -= OnFormVisibleChanged;

        _hookedForm = form;

        if (_hookedForm != null)
            _hookedForm.VisibleChanged += OnFormVisibleChanged;
    }

    private void OnFormVisibleChanged(object? sender, EventArgs e)
    {
        if (_hookedForm == null) return;
        if (!_hookedForm.Visible)
            FinishAnimation();
        else
            SyncAllPageBounds();
    }

    public void AddPage(string category, Control page)
    {
        if (page == null) return;
        _pages.Add(page);
        _categories.Add(category);

        // Pages are laid out manually so Dock never has to be toggled during a switch.
        page.Dock = DockStyle.None;
        page.Bounds = FullPageBounds(0);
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
        if (content == null) return;
        int idx = _pages.IndexOf(content);
        if (idx >= 0)
        {
            ShowPage(idx);
        }
        else if (!_pageArea.Controls.Contains(content))
        {
            // Ad-hoc content (for example from custom callers).
            _pages.Add(content);
            _categories.Add(string.Empty);
            content.Dock = DockStyle.None;
            content.Bounds = FullPageBounds(0);
            content.Visible = false;
            _pageArea.Controls.Add(content);
            ShowPage(_pages.Count - 1);
        }
    }

    private Size ContentSize()
    {
        var cs = _pageArea.ClientSize;
        return new Size(Math.Max(1, cs.Width), Math.Max(1, cs.Height));
    }

    private Rectangle FullPageBounds(int offsetX)
    {
        var size = ContentSize();
        return new Rectangle(offsetX, 0, size.Width, size.Height);
    }

    private void ShowPage(int index)
    {
        if (index < 0 || index >= _pages.Count) return;
        var page = _pages[index];
        if (page.IsDisposed) return;

        if (index == _activeIndex)
        {
            // Same category: settle an in-flight animation (if any) and re-announce.
            if (_animating) FinishAnimation();
            else SetPageBounds(page, FullPageBounds(0));
            RaiseCategory(index);
            return;
        }

        int previous = _activeIndex;
        var size = ContentSize();
        bool canAnimate = previous >= 0
            && IsHandleCreated && Visible
            && size.Width > 1 && size.Height > 1;

        StopAnimation();

        _pageArea.SuspendLayout();
        try
        {
            // Snap the outgoing page to its final full bounds and hide it first,
            // so an interrupted animation never leaves an overlapping ghost.
            if (previous >= 0 && previous < _pages.Count)
            {
                var oldPage = _pages[previous];
                if (!oldPage.IsDisposed)
                {
                    oldPage.Visible = false;
                    SetPageBounds(oldPage, FullPageBounds(0));
                }
            }

            _activeIndex = index;

            if (canAnimate)
            {
                // Slide in from the right when moving forward, from the left when going back.
                int direction = index > previous ? 1 : -1;
                _animFromX = direction * SlideDistance;
                SetPageBounds(page, FullPageBounds(_animFromX));
                page.Visible = true;
                _animating = true;
                _animClock.Restart();
                _animTimer.Start();
            }
            else
            {
                // First show (including startup Terminal), hidden/minimized states:
                // appear immediately, with no animation or layout glitch.
                SetPageBounds(page, FullPageBounds(0));
                page.Visible = true;
            }
        }
        finally
        {
            _pageArea.ResumeLayout(false);
        }

        RaiseCategory(index);
    }

    private void RaiseCategory(int index)
    {
        var name = index >= 0 && index < _categories.Count && !string.IsNullOrEmpty(_categories[index])
            ? _categories[index]
            : null;
        CategoryChanged?.Invoke(name);
    }

    private static void SetPageBounds(Control page, Rectangle bounds)
    {
        if (page.IsDisposed) return;
        if (page.Bounds != bounds)
            page.Bounds = bounds;
    }

    private int CurrentAnimX()
    {
        double t = Math.Clamp(_animClock.ElapsedMilliseconds / (double)AnimDurationMs, 0, 1);
        // Ease-out cubic: fast start, smooth settle.
        double eased = 1 - Math.Pow(1 - t, 3);
        return (int)Math.Round(_animFromX * (1 - eased));
    }

    private void OnAnimationTick(object? sender, EventArgs e)
    {
        if (!_animating || _activeIndex < 0 || _activeIndex >= _pages.Count)
        {
            StopAnimation();
            return;
        }

        // Hidden form / hidden host: never keep animating off-screen.
        if (!IsHandleCreated || !Visible || (_hookedForm != null && !_hookedForm.Visible))
        {
            FinishAnimation();
            return;
        }

        var page = _pages[_activeIndex];
        if (page.IsDisposed || !page.Visible)
        {
            FinishAnimation();
            return;
        }

        if (_animClock.ElapsedMilliseconds >= AnimDurationMs)
        {
            FinishAnimation();
            return;
        }

        var size = ContentSize();
        if (size.Width <= 1 || size.Height <= 1)
        {
            FinishAnimation();
            return;
        }

        int x = CurrentAnimX();
        // Only translate the page horizontally; its size stays the full content
        // rectangle for the entire animation, so its inner layout never jumps.
        var bounds = new Rectangle(x, 0, size.Width, size.Height);
        if (page.Bounds != bounds)
            page.Bounds = bounds;
    }

    private void StopAnimation()
    {
        _animTimer.Stop();
        _animClock.Reset();
        _animating = false;
    }

    private void FinishAnimation()
    {
        StopAnimation();
        if (_activeIndex >= 0 && _activeIndex < _pages.Count)
        {
            var page = _pages[_activeIndex];
            if (!page.IsDisposed)
                SetPageBounds(page, FullPageBounds(0));
        }
    }

    /// <summary>
    /// Keeps every page fitted to the content area on resize. A resize also
    /// settles any in-flight slide immediately so no offset is left behind.
    /// </summary>
    private void SyncAllPageBounds()
    {
        if (_animating) StopAnimation();

        var bounds = FullPageBounds(0);
        foreach (var page in _pages)
        {
            if (!page.IsDisposed)
                SetPageBounds(page, bounds);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_hookedForm != null)
            {
                _hookedForm.VisibleChanged -= OnFormVisibleChanged;
                _hookedForm = null;
            }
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
