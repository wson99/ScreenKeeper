using System;
using System.Drawing;
using System.Windows.Forms;

namespace ScreenCapture;

public partial class SmartScrollCaptureForm : Form
{
    private IntPtr _selectedWindow;
    private Rectangle _windowRect;
    private ScrollStitcher _stitcher = new();
    private bool _isCapturing = false;

    // Message filter reference for cleanup
    private MouseWheelClickFilter? _wheelFilter = null;

    // Timer for periodic capture polling
    private System.Windows.Forms.Timer? _captureTimer = null;

    public SmartScrollCaptureForm(IntPtr window, Rectangle rect)
    {
        _selectedWindow = window;
        _windowRect = rect;

        InitializeComponent();
        this.Text = "Smart Scroll Capture (Auto)";
        this.Width = 700;
        this.Height = 550;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.TopMost = true;
    }

    private void InitializeComponent()
    {
        var lblInstructions = new Label
        {
            Text = "✓ Auto-capture enabled - captures as you scroll\n" +
                   "✓ Scroll the target window using your mouse wheel\n" +
                   "✓ Only new content is added - overlapping areas are removed\n" +
                   "✓ Click the MOUSE WHEEL (middle button) OR click 'Done Capturing' button\n\n" +
                   "Result: Single tall image (taller than screen height)",
            Location = new Point(10, 10),
            Size = new Size(680, 90),
            AutoSize = false,
            Font = new Font("Segoe UI", 10)
        };
        this.Controls.Add(lblInstructions);

        var lblStatus = new Label
        {
            Name = "lblStatus",
            Text = "Status: Waiting to start... Scroll now!",
            Location = new Point(10, 100),
            Size = new Size(680, 25),
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            ForeColor = Color.DarkBlue
        };
        this.Controls.Add(lblStatus);

        var lblInfo = new Label
        {
            Name = "lblInfo",
            Text = "Captured: 0 | Last capture: waiting...",
            Location = new Point(10, 125),
            Size = new Size(680, 20),
            Font = new Font("Segoe UI", 9)
        };
        this.Controls.Add(lblInfo);

        var picPreview = new PictureBox
        {
            Name = "picPreview",
            Location = new Point(10, 155),
            Size = new Size(680, 220),
            BorderStyle = BorderStyle.FixedSingle,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.LightGray
        };
        this.Controls.Add(picPreview);

        var pnlButtons = new Panel
        {
            Location = new Point(10, 385),
            Size = new Size(680, 50),
            BackColor = Color.LightGray
        };

        var btnDone = new Button
        {
            Text = "✓ DONE CAPTURING",
            Location = new Point(10, 10),
            Size = new Size(330, 35),
            BackColor = Color.LimeGreen,
            ForeColor = Color.Black,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            DialogResult = DialogResult.OK
        };
        btnDone.Click += (s, e) => CompleteCaptureProcess();
        pnlButtons.Controls.Add(btnDone);

        var btnClear = new Button
        {
            Text = "Clear All",
            Location = new Point(350, 10),
            Size = new Size(320, 35),
            BackColor = Color.LightCoral,
            Font = new Font("Segoe UI", 11)
        };
        btnClear.Click += (s, e) => ClearAllCaptures();
        pnlButtons.Controls.Add(btnClear);

        this.Controls.Add(pnlButtons);

        this.Load += (s, e) => StartCapturing();
        this.FormClosing += (s, e) =>
        {
            StopCapturing();
            if (_wheelFilter != null)
            {
                Application.RemoveMessageFilter(_wheelFilter);
                _wheelFilter = null;
            }
        };
    }

    private void StartCapturing()
    {
        try
        {
            _isCapturing = true;
            NativeWindow.SetForegroundWindow(_selectedWindow);
            System.Threading.Thread.Sleep(200);

            _wheelFilter = new MouseWheelClickFilter(this);
            Application.AddMessageFilter(_wheelFilter);

            _captureTimer = new System.Windows.Forms.Timer { Interval = 150 };
            _captureTimer.Tick += (s, e) => CaptureCurrentPosition();
            _captureTimer.Start();

            SetStatus("Status: Capturing... Scroll the window and I'll auto-capture!");
            CaptureCurrentPosition();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error starting capture: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }

    private void StopCapturing()
    {
        _isCapturing = false;
        if (_captureTimer != null)
        {
            _captureTimer.Stop();
            _captureTimer.Dispose();
            _captureTimer = null;
        }
    }

    private void SetStatus(string text)
    {
        if (this.Controls["lblStatus"] is Label lbl) lbl.Text = text;
    }

    private void ClearAllCaptures()
    {
        _stitcher.Dispose();
        _stitcher = new ScrollStitcher();

        SetStatus("Status: Cleared! Scroll to capture again...");
        if (this.Controls["lblInfo"] is Label lblInfo) lblInfo.Text = "Captured: 0";
        if (this.Controls["picPreview"] is PictureBox pic) pic.Image = null;
    }

    public void OnMouseWheelClick()
    {
        if (_stitcher.Composite == null)
        {
            MessageBox.Show("Please scroll and capture at least one position before stopping.", "No Captures", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        CompleteCaptureProcess();
    }

    private void CompleteCaptureProcess()
    {
        StopCapturing();
        this.DialogResult = DialogResult.OK;
        this.Close();
    }

    public void OnMouseWheel(int delta)
    {
        if (!_isCapturing) return;

        // Small delay to let the window render the new content
        System.Threading.Thread.Sleep(100);
        CaptureCurrentPosition();
    }

    private void CaptureCurrentPosition()
    {
        if (!_isCapturing) return;

        try
        {
            using var frame = new Bitmap(_windowRect.Width, _windowRect.Height);
            using (var g = Graphics.FromImage(frame))
            {
                g.CopyFromScreen(_windowRect.Location, Point.Empty, _windowRect.Size);
            }

            if (!_stitcher.Add(frame)) return;

            var composite = _stitcher.Composite!;
            SetStatus($"Status: Capturing... ({_stitcher.FrameCount} positions captured)");
            if (this.Controls["lblInfo"] is Label lblInfo)
            {
                int duplicatesRemoved = _stitcher.FrameCount * _windowRect.Height - composite.Height;
                lblInfo.Text = $"Captured: {_stitcher.FrameCount} | Composite height: {composite.Height}px | " +
                               $"Duplicates removed: {duplicatesRemoved}px";
            }

            if (this.Controls["picPreview"] is PictureBox pic)
            {
                // The stitcher replaces its bitmap when it grows, so give the preview its own copy.
                var old = pic.Image;
                pic.Image = new Bitmap(composite);
                old?.Dispose();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SMART SCROLL ERROR] {ex.Message}");
        }
    }

    // Returns the stitched image; the caller owns it.
    public Bitmap? GetComposite()
    {
        var composite = _stitcher.Composite;
        return composite == null ? null : new Bitmap(composite);
    }
}

// Message filter to detect mouse wheel clicks
public class MouseWheelClickFilter : IMessageFilter
{
    private SmartScrollCaptureForm _form;

    public MouseWheelClickFilter(SmartScrollCaptureForm form)
    {
        _form = form;
    }

    public bool PreFilterMessage(ref Message m)
    {
        // Only intercept messages for the target window, not the dialog itself
        if (m.HWnd == _form.Handle)
        {
            return false;
        }

        if (m.Msg == 0x020A) // WM_MOUSEWHEEL
        {
            int wheelDelta = (int)m.WParam >> 16;
            _form.OnMouseWheel(wheelDelta);
            return false; // let the target window scroll too
        }

        if (m.Msg == 0x0207) // WM_MBUTTONDOWN
        {
            _form.OnMouseWheelClick();
            return true; // consume so the browser doesn't autoscroll
        }

        return false;
    }
}
