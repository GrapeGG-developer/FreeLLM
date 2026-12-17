using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Metro tile grid: large square tiles with big text, true Metro/Windows 8 style.
/// </summary>
internal sealed class MetroTileGrid : Control
{
    private readonly List<MetroTile> _tiles = new();
    private MetroTile? _selectedTile;
    private int _columns;
    private int _rows;
    private int _tileSize = 200; // Large tiles for Metro feel
    private int _tileSpacing = 20;
    private int _padding = 40;

    public void AddTile(string title, string description, Icon icon, Control content)
    {
        var tile = new MetroTile(title, description, icon, content)
        {
            Size = new Size(_tileSize, _tileSize),
            Tag = content
        };
        tile.Click += (s, e) => SelectTile(tile);
        _tiles.Add(tile);
        UpdateLayout();
    }

    private void SelectTile(MetroTile tile)
    {
        _selectedTile = tile;
        foreach (var t in _tiles)
        {
            t.Selected = t == tile;
        }

        // Raise event to show content
        var content = tile.Tag as Control;
        if (content != null && Parent is MetroContentHost host)
        {
            host.ShowContent(content);
        }

        Invalidate();
    }

    public void UpdateLayout()
    {
        if (Parent == null || _tiles.Count == 0) return;

        // Calculate available space with consistent padding
        int availableWidth = Width - _padding * 2;
        int availableHeight = Height - _padding * 2;

        // Determine how many columns fit
        _columns = Math.Max(1, (availableWidth + _tileSpacing) / (_tileSize + _tileSpacing));
        _rows = Math.Max(1, (int)Math.Ceiling((double)_tiles.Count / _columns));

        // Calculate total grid size and center it
        int gridWidth = _columns * _tileSize + (_columns - 1) * _tileSpacing;
        int gridHeight = _rows * _tileSize + (_rows - 1) * _tileSpacing;

        int startX = _padding + (availableWidth - gridWidth) / 2;
        int startY = _padding + (availableHeight - gridHeight) / 2;

        // Position tiles with even spacing
        for (int i = 0; i < _tiles.Count; i++)
        {
            int row = i / _columns;
            int col = i % _columns;
            int x = startX + col * (_tileSize + _tileSpacing);
            int y = startY + row * (_tileSize + _tileSpacing);

            _tiles[i].Location = new Point(x, y);
        }

        Invalidate();
    }

    public MetroTileGrid()
    {
        BackColor = WayPalette.Surface;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.AllPaintingInWmPaint, true);
        DoubleBuffered = true;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateLayout();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);

        // Draw background pattern for Metro feel
        using (var bgBrush = new SolidBrush(WayPalette.Surface))
            g.FillRectangle(bgBrush, ClientRectangle);

        // Draw tiles
        foreach (var tile in _tiles)
        {
            tile.Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        // Check if clicked on a tile
        foreach (var tile in _tiles)
        {
            if (tile.Bounds.Contains(e.Location))
            {
                SelectTile(tile);
                return;
            }
        }
    }
}

/// <summary>
/// Individual Metro tile with large text and icon.
/// </summary>
internal sealed class MetroTile : Control
{
    public string Title { get; }
    public string Description { get; }
    public Icon Icon { get; }
    public Control Content { get; }
    public bool Selected { get; set; }

    public MetroTile(string title, string description, Icon icon, Control content)
    {
        Title = title;
        Description = description;
        Icon = icon;
        Content = content;
        BackColor = WayPalette.Surface;
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);

        // Tile background
        Color tileColor = Selected ? WayPalette.Tile : WayPalette.Surface;
        if (Selected)
        {
            // Accent border for selected tile
            using (var pen = new Pen(WayPalette.Accent, 4))
                g.DrawRectangle(pen, 2, 2, Width - 4, Height - 4);
        }

        // Icon
        if (Icon != null)
        {
            int iconSize = 64;
            int iconX = (Width - iconSize) / 2;
            int iconY = 30;
            // Preserve aspect ratio
            int iconW = iconSize;
            int iconH = (int)((double)Icon.Height * iconSize / Icon.Width);
            if (iconH > iconSize)
            {
                iconH = iconSize;
                iconW = (int)((double)Icon.Width * iconSize / Icon.Height);
                iconX = (Width - iconW) / 2;
            }
            else
            {
                iconY = (Height - iconH) / 2;
            }
            g.DrawIcon(Icon, new Rectangle(iconX, iconY, iconW, iconH));
        }

        // Title - large thin text
        using (var titleFont = WayFonts.ThinFont(20f))
        using (var titleBrush = new SolidBrush(Selected ? WayPalette.Text : WayPalette.Text))
        {
            var titleFormat = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Near
            };
            g.DrawString(Title, titleFont, titleBrush,
                new RectangleF(20, 100, Width - 40, 40), titleFormat);
        }

        // Description - smaller text
        using (var descFont = WayFonts.ThinFont(12f))
        using (var descBrush = new SolidBrush(WayPalette.TextSecondary))
        {
            var descFormat = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Near,
                Trimming = StringTrimming.EllipsisCharacter
            };
            g.DrawString(Description, descFont, descBrush,
                new RectangleF(20, 140, Width - 40, 30), descFormat);
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        BackColor = WayPalette.TileHover;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        BackColor = WayPalette.Surface;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        BackColor = WayPalette.TilePress;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        BackColor = Selected ? WayPalette.Tile : WayPalette.TileHover;
        Invalidate();
    }
}