using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ScreenCapture;

public class ImagePreviewForm : Form
{
    private Bitmap? _image;
    private PictureBox? _previewBox;
    private TextBox? _prefixTextBox;
    private CheckBox? _includeDateTimeCheckBox;
    private TextBox? _customTextBox;
    private Label? _filenamePreviewLabel;
    private FolderBrowserDialog? _folderBrowser;
    public string SelectedPath { get; private set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots");
    public string FileName { get; private set; } = "";

    public ImagePreviewForm(Bitmap image)
    {
        _image = image;
        this.Text = "Image Preview & Save Options";
        this.Size = new Size(900, 700);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.FormBorderStyle = FormBorderStyle.Sizable;
        SetupUI();
        UpdateFilenamePreview();
    }

    private void SetupUI()
    {
        var mainPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
        mainPanel.AutoScroll = true;

        // Top section: Preview image
        var previewLabel = new Label { Text = "Image Preview:", AutoSize = true, Location = new Point(10, 10) };
        mainPanel.Controls.Add(previewLabel);

        _previewBox = new PictureBox
        {
            Image = _image,
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle,
            Location = new Point(10, 35),
            Size = new Size(400, 400),
            BackColor = Color.White,
        };
        mainPanel.Controls.Add(_previewBox);

        // Right section: Options
        var optionsX = 430;

        // Location selection
        var locationLabel = new Label { Text = "Save Location:", AutoSize = true, Location = new Point(optionsX, 10) };
        mainPanel.Controls.Add(locationLabel);

        var locationDisplay = new TextBox
        {
            Text = SelectedPath,
            ReadOnly = true,
            Location = new Point(optionsX, 35),
            Width = 400,
            Height = 25,
        };
        mainPanel.Controls.Add(locationDisplay);

        var browseBtn = new Button
        {
            Text = "Browse...",
            Location = new Point(optionsX + 410, 35),
            Width = 80,
            Height = 25,
        };
        browseBtn.Click += (s, e) =>
        {
            _folderBrowser ??= new FolderBrowserDialog();
            _folderBrowser.SelectedPath = SelectedPath;
            if (_folderBrowser.ShowDialog() == DialogResult.OK)
            {
                SelectedPath = _folderBrowser.SelectedPath;
                locationDisplay.Text = SelectedPath;
                UpdateFilenamePreview();
            }
        };
        mainPanel.Controls.Add(browseBtn);

        // Prefix
        var prefixLabel = new Label { Text = "Filename Prefix:", AutoSize = true, Location = new Point(optionsX, 75) };
        mainPanel.Controls.Add(prefixLabel);

        _prefixTextBox = new TextBox
        {
            Text = "Screenshot",
            Location = new Point(optionsX, 100),
            Width = 490,
            Height = 25,
        };
        _prefixTextBox.TextChanged += (s, e) => UpdateFilenamePreview();
        mainPanel.Controls.Add(_prefixTextBox);

        // Date/Time checkbox
        _includeDateTimeCheckBox = new CheckBox
        {
            Text = "Include Date/Time (YYYY-MM-DD_HH-MM-SS)",
            Checked = true,
            Location = new Point(optionsX, 135),
            Width = 490,
            Height = 25,
            AutoSize = true,
        };
        _includeDateTimeCheckBox.CheckedChanged += (s, e) => UpdateFilenamePreview();
        mainPanel.Controls.Add(_includeDateTimeCheckBox);

        // Custom text
        var customLabel = new Label { Text = "Custom Text (optional):", AutoSize = true, Location = new Point(optionsX, 170) };
        mainPanel.Controls.Add(customLabel);

        _customTextBox = new TextBox
        {
            Location = new Point(optionsX, 195),
            Width = 490,
            Height = 25,
        };
        _customTextBox.TextChanged += (s, e) => UpdateFilenamePreview();
        mainPanel.Controls.Add(_customTextBox);

        var customHint = new Label
        {
            Text = "e.g., 'report', 'final', etc.",
            AutoSize = true,
            Location = new Point(optionsX, 225),
            Font = new Font(this.Font, FontStyle.Italic),
            ForeColor = Color.Gray,
        };
        mainPanel.Controls.Add(customHint);

        // Filename preview
        var previewLabel2 = new Label { Text = "Generated Filename:", AutoSize = true, Location = new Point(optionsX, 255) };
        mainPanel.Controls.Add(previewLabel2);

        _filenamePreviewLabel = new Label
        {
            Text = "",
            Location = new Point(optionsX, 280),
            Width = 490,
            Height = 60,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(5),
            BackColor = Color.LightGray,
            AutoSize = false,
        };
        mainPanel.Controls.Add(_filenamePreviewLabel);

        // Format selection
        var formatLabel = new Label { Text = "Image Format:", AutoSize = true, Location = new Point(optionsX, 350) };
        mainPanel.Controls.Add(formatLabel);

        var formatCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(optionsX, 375),
            Width = 200,
        };
        formatCombo.Items.AddRange(new object[] { "PNG", "JPEG", "BMP", "GIF", "TIFF" });
        formatCombo.SelectedIndex = 0;
        mainPanel.Controls.Add(formatCombo);

        // Buttons at bottom
        var saveBtn = new Button
        {
            Text = "Save Image",
            Location = new Point(optionsX, 420),
            Width = 100,
            Height = 40,
        };
        saveBtn.Click += (s, e) =>
        {
            if (string.IsNullOrWhiteSpace(_filenamePreviewLabel!.Text))
            {
                MessageBox.Show("Please configure a valid filename.", "Invalid Filename", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            FileName = _filenamePreviewLabel.Text.Split('\n')[0];
            this.DialogResult = DialogResult.OK;
        };
        mainPanel.Controls.Add(saveBtn);

        var cancelBtn = new Button
        {
            Text = "Cancel",
            Location = new Point(optionsX + 110, 420),
            Width = 100,
            Height = 40,
        };
        cancelBtn.Click += (s, e) => this.DialogResult = DialogResult.Cancel;
        mainPanel.Controls.Add(cancelBtn);

        this.Controls.Add(mainPanel);
        this.FormClosing += (s, e) =>
        {
            if (this.DialogResult != DialogResult.OK)
            {
                _image?.Dispose();
            }
        };
    }

    private void UpdateFilenamePreview()
    {
        if (_filenamePreviewLabel == null) return;

        var prefix = _prefixTextBox?.Text ?? "Screenshot";
        var customText = _customTextBox?.Text?.Trim() ?? "";
        var includeDateTime = _includeDateTimeCheckBox?.Checked ?? true;

        var parts = new System.Collections.Generic.List<string> { prefix };

        if (includeDateTime)
        {
            parts.Add(DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
        }

        if (!string.IsNullOrEmpty(customText))
        {
            parts.Add(customText);
        }

        var filename = string.Join("_", parts) + ".png";
        var fullPath = Path.Combine(SelectedPath, filename);

        _filenamePreviewLabel.Text = $"{filename}\n\nFull path:\n{fullPath}";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _image?.Dispose();
            _previewBox?.Dispose();
            _folderBrowser?.Dispose();
        }
        base.Dispose(disposing);
    }
}

