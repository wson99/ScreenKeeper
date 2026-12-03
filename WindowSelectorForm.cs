using System;
using System.Drawing;
using System.Windows.Forms;

namespace ScreenCapture;

// Full-desktop overlay: hover highlights the window under the cursor, click selects it, Escape cancels.
public partial class WindowSelectorForm : Form
{
    private IntPtr _selectedWindow = IntPtr.Zero;
    private IntPtr _hoverWindow = IntPtr.Zero;
    private Rectangle _hoverRect = Rectangle.Empty;

    public IntPtr SelectedWindow => _selectedWindow;

    public WindowSelectorForm()
    {
        this.FormBorderStyle = FormBorderStyle.None;
        this.StartPosition = FormStartPosition.Manual;
        this.Bounds = SystemInformation.VirtualScreen;
        this.BackColor = Color.Black;
        this.Opacity = 0.3;
        this.TopMost = true;
        this.ShowInTaskbar = false;
        this.DoubleBuffered = true;
        this.Cursor = Cursors.Hand;

        this.MouseMove += (s, e) => UpdateHover(Cursor.Position);
        this.MouseDown += WindowSelector_MouseDown;
        this.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            }
        };
    }

    private void WindowSelector_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;

        UpdateHover(Cursor.Position);
        if (_hoverWindow == IntPtr.Zero) return;

        _selectedWindow = _hoverWindow;
        this.DialogResult = DialogResult.OK;
        this.Close();
    }

    private void UpdateHover(Point screenPoint)
    {
        var hWnd = FindWindowAt(screenPoint, out var rect);
        if (hWnd == _hoverWindow && rect == _hoverRect) return;

        _hoverWindow = hWnd;
        _hoverRect = rect;
        this.Invalidate();
    }

    // EnumWindows walks top to bottom in z-order, so the first match is the visible window under the point.
    private IntPtr FindWindowAt(Point screenPoint, out Rectangle rect)
    {
        IntPtr found = IntPtr.Zero;
        var foundRect = Rectangle.Empty;

        NativeWindow.EnumWindows((hWnd, lParam) =>
        {
            if (hWnd == this.Handle || !NativeWindow.IsWindowVisible(hWnd) || NativeWindow.IsIconic(hWnd))
                return true;
            if (!HasTitle(hWnd) || !NativeWindow.GetWindowRect(hWnd, out var r))
                return true;

            var bounds = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
            if (bounds.Width <= 0 || bounds.Height <= 0 || !bounds.Contains(screenPoint))
                return true;

            found = hWnd;
            foundRect = bounds;
            return false;
        }, IntPtr.Zero);

        rect = foundRect;
        return found;
    }

    private static bool HasTitle(IntPtr hWnd)
    {
        int length = NativeWindow.GetWindowTextLength(hWnd);
        if (length == 0) return false;

        var sb = new System.Text.StringBuilder(length + 1);
        NativeWindow.GetWindowText(hWnd, sb, length + 1);
        return !string.IsNullOrWhiteSpace(sb.ToString());
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        if (_hoverWindow == IntPtr.Zero) return;

        var clientRect = new Rectangle(PointToClient(_hoverRect.Location), _hoverRect.Size);
        using (var brush = new SolidBrush(Color.FromArgb(100, 0, 150, 255)))
        using (var pen = new Pen(Color.DeepSkyBlue, 3))
        {
            e.Graphics.FillRectangle(brush, clientRect);
            e.Graphics.DrawRectangle(pen, clientRect);
        }
    }
}
