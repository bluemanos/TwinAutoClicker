using System.Drawing;
using System.Windows.Forms;

namespace TwinAutoClicker;

/// <summary>Dims all screens and reports the point the user clicks.</summary>
internal sealed class PickPositionForm : Form
{
    public PickPositionForm()
    {
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = SystemInformation.VirtualScreen;
        BackColor = Color.Black;
        Opacity = 0.35;
        ShowInTaskbar = false;
        TopMost = true;
        KeyPreview = true;
        Cursor = Cursors.Cross;
        DoubleBuffered = true;
    }

    public Point PickedPosition { get; private set; }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            PickedPosition = PointToScreen(e.Location);
            DialogResult = DialogResult.OK;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape)
        {
            DialogResult = DialogResult.Cancel;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var font = new Font("Segoe UI", 24);
        foreach (var screen in Screen.AllScreens)
        {
            TextRenderer.DrawText(
                e.Graphics,
                "Click the target position (Esc cancels)",
                font,
                RectangleToClient(screen.Bounds),
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }
    }
}
