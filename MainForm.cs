using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ScreenCapture;

public partial class MainForm : Form
{
    private CaptureMode _captureMode = CaptureMode.FullScreen;
    private Rectangle _selectedArea;
    private IntPtr _selectedWindow;
    private Bitmap? _capturedImage;

    public MainForm()
    {
        this.Text = "Screen Capture Tool";
        this.Size = new Size(400, 300);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        SetupUI();
    }

    private void SetupUI()
    {
        var panel = new Panel { Dock = DockStyle.Top, Height = 100, Padding = new Padding(10) };

        var modeLabel = new Label { Text = "Capture Mode:", AutoSize = true, Location = new Point(10, 10) };
        panel.Controls.Add(modeLabel);

        var modeCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(100, 10),
            Width = 150,
        };
        modeCombo.Items.AddRange(new object[] { "Full Screen", "Rectangle", "Window" });
        modeCombo.SelectedIndex = 0;
        modeCombo.SelectedIndexChanged += (s, e) =>
        {
            _captureMode = (CaptureMode)modeCombo.SelectedIndex;
        };
        panel.Controls.Add(modeCombo);

        var captureBtn = new Button
        {
            Text = "Capture",
            Location = new Point(10, 40),
            Width = 100,
            Height = 40,
        };
        captureBtn.Click += CaptureButton_Click;
        panel.Controls.Add(captureBtn);

        var saveBtn = new Button
        {
            Text = "Save",
            Location = new Point(120, 40),
            Width = 100,
            Height = 40,
            Enabled = false,
        };
        saveBtn.Click += SaveButton_Click;
        panel.Controls.Add(saveBtn);

        this.Controls.Add(panel);
        this.Tag = saveBtn;
    }

    private void CaptureButton_Click(object? sender, EventArgs e)
    {
        switch (_captureMode)
        {
            case CaptureMode.FullScreen:
                CaptureFullScreen();
                break;
            case CaptureMode.Rectangle:
                CaptureRectangle();
                break;
            case CaptureMode.Window:
                CaptureWindow();
                break;
        }
    }

    private void CaptureFullScreen()
    {
        _capturedImage?.Dispose();
        var bounds = SystemInformation.VirtualScreen;
        _capturedImage = new Bitmap(bounds.Width, bounds.Height);
        using (var g = Graphics.FromImage(_capturedImage))
        {
            g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
        }
        ShowPreviewDialog();
    }

    private void CaptureRectangle()
    {
        this.Hide();
        System.Threading.Thread.Sleep(500);

        var selectorForm = new RectangleSelectorForm();
        if (selectorForm.ShowDialog() == DialogResult.OK)
        {
            _selectedArea = selectorForm.SelectedRectangle;
            _capturedImage?.Dispose();
            _capturedImage = new Bitmap(_selectedArea.Width, _selectedArea.Height);
            using (var g = Graphics.FromImage(_capturedImage))
            {
                g.CopyFromScreen(_selectedArea.Location, Point.Empty, _selectedArea.Size);
            }
            this.Show();
            ShowPreviewDialog();
        }
        else
        {
            this.Show();
        }
    }

    private void CaptureWindow()
    {
        this.Hide();
        System.Threading.Thread.Sleep(500);

        // Show window selector form
        var windowSelector = new WindowSelectorForm();
        if (windowSelector.ShowDialog() != DialogResult.OK)
        {
            this.Show();
            return;
        }

        _selectedWindow = windowSelector.SelectedWindow;
        
        if (_selectedWindow == IntPtr.Zero)
        {
            MessageBox.Show("Failed to get window handle.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            this.Show();
            return;
        }

        NativeWindow.GetWindowRect(_selectedWindow, out var rect);
        var windowRect = new Rectangle(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);

        // Show smart scroll capture dialog (auto-capture with overlap detection)
        var scrollCapture = new SmartScrollCaptureForm(_selectedWindow, windowRect);
        if (scrollCapture.ShowDialog() != DialogResult.OK)
        {
            this.Show();
            return;
        }

        // Duplicates are already removed while capturing (ScrollStitcher)
        var composite = scrollCapture.GetComposite();
        if (composite == null)
        {
            MessageBox.Show("No captures were taken.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            this.Show();
            return;
        }

        _capturedImage?.Dispose();
        _capturedImage = composite;

        this.Show();
        ShowPreviewDialog();
    }

    private Bitmap CreateCompositeFromCaptures(List<Bitmap> captures)
    {
        if (captures.Count == 0) return null!;
        if (captures.Count == 1) return captures[0];

        // For multiple captures, stack them vertically
        // Assumes user scrolled from top to bottom
        int width = captures[0].Width;
        int height = captures[0].Height * captures.Count;

        try
        {
            var composite = new Bitmap(width, height);
            using (var g = Graphics.FromImage(composite))
            {
                g.Clear(Color.White);
                
                for (int i = 0; i < captures.Count; i++)
                {
                    int y = i * captures[i].Height;
                    g.DrawImageUnscaled(captures[i], 0, y);
                }
            }

            // Dispose original captures
            foreach (var cap in captures)
            {
                cap.Dispose();
            }

            return composite;
        }
        catch
        {
            return null!;
        }
    }

    private Bitmap CreateSmartCompositeFromCaptures(List<Bitmap> captures)
    {
        if (captures.Count == 0) return null!;
        if (captures.Count == 1) return captures[0];

        try
        {
            // Smart stitching with overlap detection
            List<int> yPositions = new() { 0 }; // First capture starts at y=0

            for (int i = 1; i < captures.Count; i++)
            {
                int overlapHeight = FindOverlapHeight(captures[i - 1], captures[i]);
                int lastY = yPositions[i - 1];
                int lastHeight = captures[i - 1].Height;
                int newY = lastY + lastHeight - overlapHeight;
                yPositions.Add(newY);
            }

            // Calculate total height needed
            int totalHeight = yPositions[yPositions.Count - 1] + captures[captures.Count - 1].Height;
            int width = captures[0].Width;

            // Create composite
            var composite = new Bitmap(width, totalHeight);
            using (var g = Graphics.FromImage(composite))
            {
                g.Clear(Color.White);

                for (int i = 0; i < captures.Count; i++)
                {
                    g.DrawImageUnscaled(captures[i], 0, yPositions[i]);
                }
            }

            // Dispose original captures
            foreach (var cap in captures)
            {
                cap.Dispose();
            }

            System.Diagnostics.Debug.WriteLine($"[SMART STITCH] Created composite: {width}x{totalHeight}px from {captures.Count} captures");
            return composite;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SMART STITCH ERROR] {ex.Message}");
            return null!;
        }
    }

    private int FindOverlapHeight(Bitmap prev, Bitmap curr)
    {
        // Find how many pixels of vertical overlap between two images
        // by comparing bottom of prev with top of curr
        
        if (prev.Width != curr.Width || prev.Height != curr.Height) return 0;

        int maxOverlap = Math.Min(prev.Height / 3, 150); // Check up to 1/3 of image or 150px
        int bestOverlap = 0;

        try
        {
            for (int overlapTest = maxOverlap; overlapTest > 10; overlapTest--)
            {
                int matchCount = 0;
                int sampleCount = 0;

                // Sample pixels from bottom of prev and top of curr
                for (int x = 0; x < prev.Width; x += 20)
                {
                    for (int dy = 0; dy < overlapTest; dy += 5)
                    {
                        int prevY = prev.Height - overlapTest + dy;
                        Color c1 = prev.GetPixel(x, prevY);
                        Color c2 = curr.GetPixel(x, dy);

                        // Check if colors are similar (within tolerance)
                        if (ColorDifference(c1, c2) < 30)
                        {
                            matchCount++;
                        }
                        sampleCount++;
                    }
                }

                // If >70% of samples match, consider this the overlap
                if (sampleCount > 0 && (matchCount * 100 / sampleCount) > 70)
                {
                    bestOverlap = overlapTest;
                    break;
                }
            }
        }
        catch
        {
            bestOverlap = 0;
        }

        System.Diagnostics.Debug.WriteLine($"[OVERLAP DETECT] Found {bestOverlap}px overlap between captures");
        return bestOverlap;
    }

    private int ColorDifference(Color c1, Color c2)
    {
        // Simple color distance calculation
        int dr = Math.Abs(c1.R - c2.R);
        int dg = Math.Abs(c1.G - c2.G);
        int db = Math.Abs(c1.B - c2.B);
        return (dr + dg + db) / 3;
    }

    private Bitmap CaptureWindowWithScroll(Rectangle windowRect)
    {
        try
        {
            // For web browsers and modern apps, use mouse wheel scrolling
            // This reliably scrolls web content (more reliable than keyboard shortcuts)
            
            // Focus the window first
            NativeWindow.SetForegroundWindow(_selectedWindow);
            System.Threading.Thread.Sleep(200);
            
            // Move mouse to center of window
            int centerX = windowRect.Left + windowRect.Width / 2;
            int centerY = windowRect.Top + windowRect.Height / 2;
            System.Windows.Forms.Cursor.Position = new Point(centerX, centerY);
            System.Threading.Thread.Sleep(100);
            
            System.Diagnostics.Debug.WriteLine($"[SCROLL DEBUG] Started scroll capture for window rect: {windowRect}");
            
            // Send multiple scroll wheel UP events to reach top
            System.Diagnostics.Debug.WriteLine($"[SCROLL DEBUG] Scrolling to top with mouse wheel");
            for (int i = 0; i < 20; i++)
            {
                SendMouseWheelScroll(centerX, centerY, 120); // positive = up
                System.Threading.Thread.Sleep(50);
            }
            System.Threading.Thread.Sleep(300);
            
            // Capture position 1 (top)
            System.Diagnostics.Debug.WriteLine($"[SCROLL DEBUG] Capturing position 1 (top)");
            var cap1 = new Bitmap(windowRect.Width, windowRect.Height);
            using (var g = Graphics.FromImage(cap1))
            {
                g.CopyFromScreen(windowRect.Location, Point.Empty, windowRect.Size);
            }
            
            // Scroll DOWN to capture bottom
            System.Diagnostics.Debug.WriteLine($"[SCROLL DEBUG] Scrolling down with mouse wheel");
            for (int i = 0; i < 20; i++)
            {
                SendMouseWheelScroll(centerX, centerY, -120); // negative = down
                System.Threading.Thread.Sleep(50);
            }
            System.Threading.Thread.Sleep(300);
            
            var cap2 = new Bitmap(windowRect.Width, windowRect.Height);
            using (var g = Graphics.FromImage(cap2))
            {
                g.CopyFromScreen(windowRect.Location, Point.Empty, windowRect.Size);
            }
            
            // Check if content is different (indicates vertical scrolling worked)
            bool hasVerticalScroll = AreImagesDifferent(cap1, cap2);
            System.Diagnostics.Debug.WriteLine($"[SCROLL DEBUG] Vertical scroll detected: {hasVerticalScroll}");
            
            // For now, just return the composite of top and bottom
            // (Horizontal scroll is rare in most web content)
            if (hasVerticalScroll)
            {
                System.Diagnostics.Debug.WriteLine($"[SCROLL DEBUG] Creating composite from 2 vertical captures");
                return CreateVerticalComposite(cap1, cap2);
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[SCROLL DEBUG] No vertical scroll detected, returning single capture");
                cap2?.Dispose();
                return cap1;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SCROLL DEBUG] Error: {ex.Message}");
            // Fallback: capture visible area only
            try
            {
                var fallback = new Bitmap(windowRect.Width, windowRect.Height);
                using (var g = Graphics.FromImage(fallback))
                {
                    g.CopyFromScreen(windowRect.Location, Point.Empty, windowRect.Size);
                }
                return fallback;
            }
            catch
            {
                return null!;
            }
        }
    }

    private void SendMouseWheelScroll(int x, int y, int wheelDelta)
    {
        var inputs = new NativeWindow.INPUT[1];
        
        inputs[0].type = NativeWindow.INPUT_MOUSE;
        inputs[0].U.mi.dx = x;
        inputs[0].U.mi.dy = y;
        inputs[0].U.mi.mouseData = (uint)wheelDelta;
        inputs[0].U.mi.dwFlags = 0x0800; // MOUSEEVENTF_WHEEL
        
        NativeWindow.SendInput(1, inputs, Marshal.SizeOf(typeof(NativeWindow.INPUT)));
    }

    private Bitmap CreateVerticalComposite(Bitmap top, Bitmap bottom)
    {
        // Simple vertical composite: stack top and bottom
        int width = top.Width;
        int height = top.Height * 2;
        
        var composite = new Bitmap(width, height);
        using (var g = Graphics.FromImage(composite))
        {
            g.Clear(Color.White);
            g.DrawImageUnscaled(top, 0, 0);
            g.DrawImageUnscaled(bottom, 0, top.Height);
        }
        
        top.Dispose();
        bottom.Dispose();
        
        return composite;
    }

    private bool AreImagesDifferent(Bitmap img1, Bitmap img2)
    {
        // Simple check: if images are identical, scrolling didn't happen
        if (img1.Width != img2.Width || img1.Height != img2.Height) return true;
        
        // Sample a few pixels to see if they differ
        for (int x = 0; x < Math.Min(10, img1.Width); x++)
        {
            for (int y = 0; y < Math.Min(10, img1.Height); y++)
            {
                var c1 = ((System.Drawing.Bitmap)img1).GetPixel(x, y);
                var c2 = ((System.Drawing.Bitmap)img2).GetPixel(x, y);
                if (c1.ToArgb() != c2.ToArgb()) return true;
            }
        }
        return false;
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        if (_capturedImage == null)
        {
            MessageBox.Show("No image to save. Capture an image first.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using (var saveDialog = new SaveFileDialog())
        {
            saveDialog.Filter = "PNG Image|*.png|JPEG Image|*.jpg|Bitmap Image|*.bmp|All Files|*.*";
            saveDialog.DefaultExt = "png";
            saveDialog.FileName = $"capture_{DateTime.Now:yyyyMMdd_HHmmss}";

            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    _capturedImage.Save(saveDialog.FileName);
                    MessageBox.Show($"Image saved successfully to:\n{saveDialog.FileName}", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to save image: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }

    private void ShowPreviewDialog()
    {
        if (_capturedImage == null) return;

        using (var previewForm = new ImagePreviewForm(_capturedImage))
        {
            if (previewForm.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    // Create directory if it doesn't exist
                    Directory.CreateDirectory(previewForm.SelectedPath);
                    
                    var fullPath = Path.Combine(previewForm.SelectedPath, previewForm.FileName);
                    _capturedImage.Save(fullPath);
                    MessageBox.Show($"Image saved successfully to:\n{fullPath}", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    EnableSaveButton();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to save image: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }

    private void EnableSaveButton()
    {
        if (this.Tag is Button saveBtn)
        {
            saveBtn.Enabled = true;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _capturedImage?.Dispose();
        }
        base.Dispose(disposing);
    }
}

public enum CaptureMode
{
    FullScreen = 0,
    Rectangle = 1,
    Window = 2
}

