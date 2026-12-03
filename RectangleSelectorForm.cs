using System;
using System.Drawing;
using System.Windows.Forms;

namespace ScreenCapture;

public partial class RectangleSelectorForm : Form
{
    private Point _startPoint;
    private Rectangle _selectedRectangle = Rectangle.Empty;
    private bool _isSelecting;

    public Rectangle SelectedRectangle => _selectedRectangle;

    public RectangleSelectorForm()
    {
        // Cover every monitor; Maximized would only cover one.
        this.FormBorderStyle = FormBorderStyle.None;
        this.StartPosition = FormStartPosition.Manual;
        this.Bounds = SystemInformation.VirtualScreen;
        this.BackColor = Color.Black;
        this.Opacity = 0.3;
        this.TopMost = true;
        this.DoubleBuffered = true;
        this.Cursor = Cursors.Cross;

        this.MouseDown += RectangleSelector_MouseDown;
        this.MouseMove += RectangleSelector_MouseMove;
        this.MouseUp += RectangleSelector_MouseUp;
        this.KeyDown += RectangleSelector_KeyDown;
    }

    private void RectangleSelector_MouseDown(object? sender, MouseEventArgs e)
    {
        _isSelecting = true;
        _startPoint = e.Location;
    }

    private void RectangleSelector_MouseMove(object? sender, MouseEventArgs e)
    {
        if (_isSelecting)
        {
            this.Invalidate();
        }
    }

    private void RectangleSelector_MouseUp(object? sender, MouseEventArgs e)
    {
        if (!_isSelecting) return;

        _isSelecting = false;
        int x = Math.Min(_startPoint.X, e.X);
        int y = Math.Min(_startPoint.Y, e.Y);
        int width = Math.Abs(e.X - _startPoint.X);
        int height = Math.Abs(e.Y - _startPoint.Y);

        if (width > 0 && height > 0)
        {
            _selectedRectangle = new Rectangle(PointToScreen(new Point(x, y)), new Size(width, height));
            this.DialogResult = DialogResult.OK;
        }
        else
        {
            this.DialogResult = DialogResult.Cancel;
        }

        this.Close();
    }

    private void RectangleSelector_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        if (_isSelecting)
        {
            var currentPoint = this.PointToClient(Cursor.Position);
            int x = Math.Min(_startPoint.X, currentPoint.X);
            int y = Math.Min(_startPoint.Y, currentPoint.Y);
            int width = Math.Abs(currentPoint.X - _startPoint.X);
            int height = Math.Abs(currentPoint.Y - _startPoint.Y);

            if (width > 0 && height > 0)
            {
                using (var brush = new SolidBrush(Color.FromArgb(100, 0, 150, 255)))
                using (var pen = new Pen(Color.DeepSkyBlue, 2))
                {
                    e.Graphics.FillRectangle(brush, x, y, width, height);
                    e.Graphics.DrawRectangle(pen, x, y, width, height);
                }
            }
        }
    }
}

