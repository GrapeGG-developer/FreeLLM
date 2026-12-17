using System.Drawing;
using System.Windows.Forms;

namespace FreeLLM.WayUI;

/// <summary>
/// Metro content host: large tile-based interface with minimal chrome.
/// True Metro/Windows 8 style with big tiles and full-screen feel.
/// </summary>
internal sealed class MetroContentHost : Control
{
    public readonly MetroTileGrid TileGrid;
    public readonly MetroStatusPill Status;
    private readonly Panel _contentArea;

    public MetroContentHost()
    {
        BackColor = WayPalette.Surface;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);

        // Large tile grid for Metro feel
        TileGrid = new MetroTileGrid
        {
            Dock = DockStyle.Fill,
            BackColor = WayPalette.Surface
        };

        // Status pill - smaller and positioned to the right
        Status = new MetroStatusPill
        {
            Dock = DockStyle.Right,
            Width = 200,
            Height = 32
        };

        // Content area for active tile
        _contentArea = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = WayPalette.Surface,
            Visible = false // Hidden by default, shown when tile is selected
        };

        Controls.Add(_contentArea);
        Controls.Add(Status);
        Controls.Add(TileGrid);
        Status.BringToFront();
    }

    public void AddTile(string title, string description, Icon icon, Control content)
    {
        TileGrid.AddTile(title, description, icon, content);
        _contentArea.Controls.Add(content);
        content.Dock = DockStyle.Fill;
        content.Hide();
    }

    public void ShowContent(Control content)
    {
        _contentArea.Controls.Clear();
        _contentArea.Controls.Add(content);
        content.Dock = DockStyle.Fill;
        _contentArea.Visible = true;
        TileGrid.Hide();
    }

    public void ShowTiles()
    {
        _contentArea.Visible = false;
        TileGrid.Show();
    }
}