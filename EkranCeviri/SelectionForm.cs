using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace EkranCeviri;

/// <summary>Shows the frozen screen and lets the user drag a rectangle over the text.</summary>
public sealed class SelectionForm : Form
{
    private readonly Bitmap _screen, _dimmed;
    private readonly bool _black;
    private Point _start;
    private Rectangle _selection;
    private bool _dragging;

    public event Action<Rectangle>? Selected;

    public SelectionForm(Bitmap screen, Rectangle bounds)
    {
        _screen = screen;
        _dimmed = new Bitmap(screen.Width, screen.Height, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(_dimmed))
        {
            g.DrawImageUnscaled(screen, 0, 0);
            using var shade = new SolidBrush(Color.FromArgb(110, 0, 0, 0));
            g.FillRectangle(shade, 0, 0, screen.Width, screen.Height);
        }
        _black = IsBlack(screen);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = bounds;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        KeyPreview = true;
        Cursor = Cursors.Cross;
        Text = "Ekran Çeviri";
    }

    public Bitmap Crop(Rectangle r) => _screen.Clone(r, PixelFormat.Format32bppRgb);

    private static bool IsBlack(Bitmap b)
    {
        for (int y = 8; y < b.Height; y += b.Height / 24 + 1)
            for (int x = 8; x < b.Width; x += b.Width / 40 + 1)
                if (b.GetPixel(x, y) is { R: > 6 } or { G: > 6 } or { B: > 6 }) return false;
        return true;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Native.ClipCursor(IntPtr.Zero); // some games lock the mouse to their window
        Native.SetForegroundWindow(Handle);
        Activate();
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImage(_dimmed, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);
        var clear = Rectangle.Intersect(_selection, ClientRectangle);
        if (clear is { Width: > 0, Height: > 0 })
        {
            g.DrawImage(_screen, clear, clear, GraphicsUnit.Pixel);
            using var pen = new Pen(Theme.Accent, 2);
            g.DrawRectangle(pen, clear);
        }
        else
        {
            g.CompositingMode = CompositingMode.SourceOver;
            var text = _black
                ? "Ekran siyah göründü. Oyunun görüntü ayarlarından \"Kenarlıksız pencere\" modunu seç. (Esc: kapat)"
                : "Çevrilecek yazıyı dikdörtgen içine al   •   Esc: oyuna dön";
            using var font = new Font("Segoe UI", 13);
            var size = TextRenderer.MeasureText(text, font);
            var box = new Rectangle((Width - size.Width) / 2 - 16, 24, size.Width + 32, size.Height + 16);
            using var back = new SolidBrush(Theme.Back);
            g.FillRectangle(back, box);
            TextRenderer.DrawText(g, text, font, box, Theme.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right) { Close(); return; }
        if (e.Button != MouseButtons.Left) return;
        _dragging = true;
        _start = e.Location;
        _selection = Rectangle.Empty;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!_dragging) return;
        var old = _selection;
        _selection = Rectangle.FromLTRB(Math.Min(_start.X, e.X), Math.Min(_start.Y, e.Y), Math.Max(_start.X, e.X), Math.Max(_start.Y, e.Y));
        if (old.IsEmpty) { Invalidate(); return; }
        var dirty = Rectangle.Union(old, _selection);
        dirty.Inflate(4, 4);
        Invalidate(dirty);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (!_dragging || e.Button != MouseButtons.Left) return;
        _dragging = false;
        _selection.Intersect(ClientRectangle);
        if (_selection.Width >= 12 && _selection.Height >= 8) Selected?.Invoke(_selection);
        else { _selection = Rectangle.Empty; Invalidate(); }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) Close();
        base.OnKeyDown(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _screen.Dispose(); _dimmed.Dispose(); }
        base.Dispose(disposing);
    }
}
