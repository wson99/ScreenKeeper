using System;
using System.Drawing;
using System.Windows.Forms;

namespace ScreenCapture;

public class PostProcessingForm : Form
{
    private Bitmap _originalComposite;
    private Bitmap? _processedComposite;
    private PictureBox _picPreview;
    private TrackBar _cropTopTrack;
    private TrackBar _cropBottomTrack;
    private Label _lblTopCrop;
    private Label _lblBottomCrop;
    private Label _lblPreviewSize;

    public PostProcessingForm(Bitmap composite)
    {
        _originalComposite = composite;
        _processedComposite = new Bitmap(composite);

        this.Text = "Post-Processing - Remove Duplicates & Headers";
        this.Size = new Size(900, 700);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;

        SetupUI();
    }

    private void SetupUI()
    {
        // Instructions
        var lblInstructions = new Label
        {
            Text = "Post-Processing: Adjust sliders to remove duplicate areas, headers, and footers\n" +
                   "Top Crop: Remove header/title that repeats in each capture\n" +
                   "Bottom Crop: Remove footer/duplicate tail content",
            Location = new Point(10, 10),
            Size = new Size(880, 60),
            AutoSize = false,
            Font = new Font("Segoe UI", 10)
        };
        this.Controls.Add(lblInstructions);

        // Preview
        _picPreview = new PictureBox
        {
            Location = new Point(10, 70),
            Size = new Size(880, 350),
            BorderStyle = BorderStyle.FixedSingle,
            SizeMode = PictureBoxSizeMode.StretchImage,
            BackColor = Color.LightGray
        };
        this.Controls.Add(_picPreview);

        // Top Crop Label
        _lblTopCrop = new Label
        {
            Text = "Remove from Top: 0px",
            Location = new Point(10, 430),
            Size = new Size(200, 25),
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };
        this.Controls.Add(_lblTopCrop);

        // Top Crop Slider
        _cropTopTrack = new TrackBar
        {
            Location = new Point(220, 430),
            Size = new Size(670, 45),
            Minimum = 0,
            Maximum = _originalComposite.Height / 4, // Max 25% of height
            Value = 0
        };
        _cropTopTrack.ValueChanged += (s, e) =>
        {
            _lblTopCrop.Text = $"Remove from Top: {_cropTopTrack.Value}px";
            UpdatePreview();
        };
        this.Controls.Add(_cropTopTrack);

        // Bottom Crop Label
        _lblBottomCrop = new Label
        {
            Text = "Remove from Bottom: 0px",
            Location = new Point(10, 475),
            Size = new Size(200, 25),
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };
        this.Controls.Add(_lblBottomCrop);

        // Bottom Crop Slider
        _cropBottomTrack = new TrackBar
        {
            Location = new Point(220, 475),
            Size = new Size(670, 45),
            Minimum = 0,
            Maximum = _originalComposite.Height / 4, // Max 25% of height
            Value = 0
        };
        _cropBottomTrack.ValueChanged += (s, e) =>
        {
            _lblBottomCrop.Text = $"Remove from Bottom: {_cropBottomTrack.Value}px";
            UpdatePreview();
        };
        this.Controls.Add(_cropBottomTrack);

        // Size Info
        _lblPreviewSize = new Label
        {
            Text = $"Original size: {_originalComposite.Width}×{_originalComposite.Height}px | After crop: {_originalComposite.Width}×{_originalComposite.Height}px",
            Location = new Point(10, 525),
            Size = new Size(880, 25),
            Font = new Font("Segoe UI", 9)
        };
        this.Controls.Add(_lblPreviewSize);

        // Buttons
        var btnAccept = new Button
        {
            Text = "✓ Accept & Continue",
            Location = new Point(400, 625),
            Size = new Size(200, 40),
            BackColor = Color.LimeGreen,
            ForeColor = Color.Black,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            DialogResult = DialogResult.OK
        };
        btnAccept.Click += (s, e) =>
        {
            this.DialogResult = DialogResult.OK;
            this.Close();
        };
        this.Controls.Add(btnAccept);

        var btnCancel = new Button
        {
            Text = "Cancel",
            Location = new Point(610, 625),
            Size = new Size(200, 40),
            Font = new Font("Segoe UI", 11),
            DialogResult = DialogResult.Cancel
        };
        btnCancel.Click += (s, e) =>
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        };
        this.Controls.Add(btnCancel);

        UpdatePreview();
    }

    private void UpdatePreview()
    {
        try
        {
            int cropTop = _cropTopTrack.Value;
            int cropBottom = _cropBottomTrack.Value;
            int newHeight = _originalComposite.Height - cropTop - cropBottom;

            if (newHeight <= 0)
            {
                _lblPreviewSize.Text = "⚠️ Invalid crop: nothing left! Adjust sliders.";
                _picPreview.Image = null;
                return;
            }

            // Create cropped bitmap
            _processedComposite?.Dispose();
            _processedComposite = new Bitmap(_originalComposite.Width, newHeight);

            using (var g = Graphics.FromImage(_processedComposite))
            {
                // Copy the region from cropTop to (height - cropBottom)
                g.DrawImage(
                    _originalComposite,
                    new Rectangle(0, 0, _originalComposite.Width, newHeight),
                    new Rectangle(0, cropTop, _originalComposite.Width, newHeight),
                    GraphicsUnit.Pixel
                );
            }

            _picPreview.Image = _processedComposite;
            _lblPreviewSize.Text = $"Original size: {_originalComposite.Width}×{_originalComposite.Height}px | " +
                                   $"After crop: {_processedComposite.Width}×{_processedComposite.Height}px " +
                                   $"(removed {cropTop}px top, {cropBottom}px bottom)";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error updating preview: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public Bitmap GetProcessedComposite()
    {
        return _processedComposite ?? new Bitmap(_originalComposite);
    }

    public int GetTopCrop()
    {
        return _cropTopTrack.Value;
    }

    public int GetBottomCrop()
    {
        return _cropBottomTrack.Value;
    }
}
