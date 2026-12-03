using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ScreenCapture;

public partial class ScrollCaptureForm : Form
{
    private IntPtr _selectedWindow;
    private Rectangle _windowRect;
    private List<Bitmap> _captures = new();
    private int _captureCount = 0;

    public ScrollCaptureForm(IntPtr window, Rectangle rect)
    {
        _selectedWindow = window;
        _windowRect = rect;
        
        InitializeComponent();
        this.Text = "Manual Scroll Capture";
        this.Width = 600;
        this.Height = 350;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
    }

    private void InitializeComponent()
    {
        // Instructions label
        var lblInstructions = new Label
        {
            Text = "1. Scroll the DOCOVA window manually using your mouse wheel\n" +
                   "2. Click 'Capture This Position' when you want to capture\n" +
                   "3. Repeat for different scroll positions (top, middle, bottom)\n" +
                   "4. Click 'Done Capturing' when finished\n\n" +
                   "Tip: Capture at least 2 positions (top and bottom) for full content",
            Location = new Point(10, 10),
            Size = new Size(560, 100),
            AutoSize = false
        };
        this.Controls.Add(lblInstructions);

        // Status label
        var lblStatus = new Label
        {
            Name = "lblStatus",
            Text = "Captured: 0 positions",
            Location = new Point(10, 110),
            Size = new Size(560, 20)
        };
        this.Controls.Add(lblStatus);

        // Capture button
        var btnCapture = new Button
        {
            Text = "Capture This Position",
            Location = new Point(10, 140),
            Size = new Size(200, 40),
            BackColor = Color.LightGreen
        };
        btnCapture.Click += (s, e) => CaptureCurrentPosition();
        this.Controls.Add(btnCapture);

        // Done button
        var btnDone = new Button
        {
            Text = "Done Capturing",
            Location = new Point(220, 140),
            Size = new Size(200, 40),
            BackColor = Color.LightBlue
        };
        btnDone.Click += (s, e) => CompleteCaptureProcess();
        this.Controls.Add(btnDone);

        // Clear button
        var btnClear = new Button
        {
            Text = "Clear All",
            Location = new Point(430, 140),
            Size = new Size(140, 40),
            BackColor = Color.LightCoral
        };
        btnClear.Click += (s, e) => ClearAllCaptures();
        this.Controls.Add(btnClear);

        // Preview area
        var picPreview = new PictureBox
        {
            Name = "picPreview",
            Location = new Point(10, 190),
            Size = new Size(560, 120),
            BorderStyle = BorderStyle.FixedSingle,
            SizeMode = PictureBoxSizeMode.StretchImage,
            BackColor = Color.LightGray
        };
        this.Controls.Add(picPreview);
    }

    private void CaptureCurrentPosition()
    {
        try
        {
            // Capture the current viewport of the selected window
            var capture = new Bitmap(_windowRect.Width, _windowRect.Height);
            using (var g = Graphics.FromImage(capture))
            {
                g.CopyFromScreen(_windowRect.Location, Point.Empty, _windowRect.Size);
            }

            _captures.Add(capture);
            _captureCount++;

            // Update status
            var lblStatus = this.Controls["lblStatus"] as Label;
            if (lblStatus != null)
            {
                lblStatus.Text = $"Captured: {_captureCount} position(s)";
            }

            // Show preview of last capture
            var picPreview = this.Controls["picPreview"] as PictureBox;
            if (picPreview != null)
            {
                picPreview.Image = capture;
            }

            System.Diagnostics.Debug.WriteLine($"[SCROLL CAPTURE] Captured position {_captureCount}");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error capturing: {ex.Message}", "Capture Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ClearAllCaptures()
    {
        // Dispose all captures
        foreach (var cap in _captures)
        {
            cap?.Dispose();
        }
        _captures.Clear();
        _captureCount = 0;

        // Update UI
        var lblStatus = this.Controls["lblStatus"] as Label;
        if (lblStatus != null)
        {
            lblStatus.Text = "Captured: 0 positions";
        }

        var picPreview = this.Controls["picPreview"] as PictureBox;
        if (picPreview != null)
        {
            picPreview.Image = null;
        }

        System.Diagnostics.Debug.WriteLine($"[SCROLL CAPTURE] Cleared all captures");
    }

    private void CompleteCaptureProcess()
    {
        if (_captureCount == 0)
        {
            MessageBox.Show("Please capture at least one position before continuing.", "No Captures", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        this.DialogResult = DialogResult.OK;
        this.Close();
    }

    public List<Bitmap> GetCaptures()
    {
        return _captures;
    }
}
