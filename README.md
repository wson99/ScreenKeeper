# Screen Capture Tool

A Windows Forms application for capturing screenshots in three different modes: Full Screen, Rectangle Selection, and Window Capture. Features live image preview and customizable filename options.

## Features

### Capture Modes

1. **Full Screen Capture**
   - Captures the entire primary screen
   - One-click operation
   - Preserves full resolution

2. **Rectangle Selection**
   - Draw a rectangle on the screen to capture
   - Visual feedback with semi-transparent overlay
   - Press `ESC` to cancel
   - Custom area capture at any position and size

3. **Window Capture** ⭐ **v2.1 - Smart Auto-Capture with Overlap Detection**
   - Select from list of all open windows
   - Shows window titles for easy identification
   - **NEW: Fully automatic capture on scroll**
   - **NEW: Mouse wheel click to stop capturing**
   - **NEW: Overlap detection for seamless stitching**
   - **NEW: Creates single tall image (taller than screen height)**
   - Works with any scrollable content (browsers, DOCOVA, apps, documents)
   - Auto-detects duplicate content and skips unnecessary captures
   - User manually scrolls → App captures automatically
   - Overlap-based stitching removes gaps and duplicates
   - Preview before saving: See the full tall composite

### After Capture: Image Preview & Customization ⭐ **NEW in v1.2**

After each capture, an **Image Preview Dialog** appears with:

- **Live Image Preview** - See captured image at full size
- **Save Location** - Browse and select custom save directory (defaults to `Pictures\Screenshots`)
- **Filename Customization**:
  - **Prefix** - Base filename prefix (default: "Screenshot")
  - **Date/Time** - Toggle to include timestamp (YYYY-MM-DD_HH-MM-SS format)
  - **Custom Text** - Optional additional text (e.g., "report", "final", "demo")
  - **Real-time Preview** - See generated filename as you type
  - **Full Path Display** - Shows complete save location
- **Image Format** - Choose PNG, JPEG, BMP, GIF, or TIFF
- **Quick Save** - Click "Save Image" to store with custom settings

**Example Filenames:**
- `Screenshot_2026-12-02_11-50-01.png` (prefix + timestamp)
- `Screenshot_2026-12-02_11-50-01_report.png` (prefix + timestamp + custom)
- `Screenshot_report.png` (prefix + custom, no timestamp)

### Additional Features

- **Multiple Export Formats**: PNG (default), JPEG, Bitmap, GIF, TIFF
- **Custom Filenames**: Compose names with prefix, date/time, and custom text
- **Directory Creation**: Automatically creates save directories if they don't exist
- **User-Friendly UI**: Simple dropdown menu and clear buttons

## Requirements

- Windows 10/11 or later
- .NET 8.0 Runtime (included in self-contained build)

## Building from Source

### Prerequisites

- .NET 8.0 SDK or later
- Visual Studio 2022 (optional, for development)

### Build Instructions

```bash
cd C:\Users\wson\Documents\AI\Catpure
dotnet build --configuration Release
```

The compiled executable will be located at:
```
bin\Release\net8.0-windows\ScreenCapture.exe
```

## Running the Application

### From Command Line

```bash
dotnet run --configuration Release
```

### Direct Execution

```bash
.\bin\Release\net8.0-windows\ScreenCapture.exe
```

### From Windows Explorer

Navigate to `bin\Release\net8.0-windows\` and double-click `ScreenCapture.exe`

## Usage Guide

### Full Screen Mode

1. Select "Full Screen" from the Capture Mode dropdown
2. Click the "Capture" button
3. The entire screen will be captured
4. Click "Save" to choose location and filename
5. Select format and save the image

### Rectangle Mode

1. Select "Rectangle" from the Capture Mode dropdown
2. Click the "Capture" button
3. The window will hide and display a semi-transparent overlay
4. Click and drag to draw a rectangle around the area you want to capture
5. Release the mouse button to capture
6. The main window will reappear with the captured image ready to save
7. Click "Save" to export the image

**Keyboard:** Press `ESC` during rectangle selection to cancel

### Window Mode

1. Select "Window" from the Capture Mode dropdown
2. Click the "Capture" button
3. A window selection dialog will appear showing all open windows
4. Select the window you want to capture from the list
5. Click "Capture Selected" or double-click the window
6. The main window reappears with the captured window image
7. Click "Save" to export the image

**Features:**
- Lists all open, visible windows with their titles
- Refresh button to update the window list
- Double-click to capture immediately
- Window titles are truncated if too long (60+ characters)
- Shows window previews in the list

**Note:** Window capture includes scroll detection for scrollable content (web browsers, documents, etc.)

## File Structure

```
Catpure/
├── ScreenCapture.csproj           # Project configuration
├── Program.cs                      # Application entry point
├── MainForm.cs                     # Main UI form with capture logic
├── RectangleSelectorForm.cs        # Rectangle selection overlay
├── NativeWindow.cs                 # Windows API P/Invoke declarations
├── README.md                       # This file
└── bin/Release/net8.0-windows/
    └── ScreenCapture.exe           # Compiled executable
```

## Technical Details

### Windows API Integration

The application uses P/Invoke to access Windows APIs for:

- **Screen Capture**: `CopyFromScreen()` from System.Drawing.Graphics
- **Window Enumeration**: `GetForegroundWindow()`
- **Window Geometry**: `GetWindowRect()` for window dimensions
- **Scroll Information**: `GetScrollInfo()` to detect scrollable content
- **Device Context**: `GetWindowDC()` and `ReleaseDC()` for direct window access

### Native Methods (NativeWindow.cs)

```csharp
GetForegroundWindow()      // Gets the currently active window handle
GetWindowRect()            // Gets window position and dimensions
GetWindowDC()              // Gets device context for a window
ReleaseDC()                // Releases device context
GetScrollInfo()            // Gets scroll bar information
SetScrollPos()             // Sets scroll position
GetScrollPos()             // Gets current scroll position
```

### Image Processing

- **Graphics.CopyFromScreen()**: Direct pixel copy from screen to bitmap
- **Bitmap**: .NET System.Drawing for image manipulation
- **SaveFileDialog**: Standard Windows file save dialog

## Keyboard Shortcuts

| Shortcut | Action |
|----------|--------|
| `ESC`    | Cancel rectangle selection |

## Troubleshooting

### Application won't start
- Ensure .NET 8.0 runtime is installed
- Try running from command line to see error messages
- Check Windows Defender/antivirus isn't blocking the executable

### No image appears after capture
- Ensure the window you're trying to capture is fully visible
- Try Full Screen capture to verify the application is working
- For window capture, make sure the target window is on the same monitor

### Save dialog doesn't appear
- Check that your user account has write permissions to the target directory
- Try saving to Documents or Desktop folder
- Ensure antivirus isn't blocking file operations

### Rectangle selection isn't working
- Make sure the mouse is fully inside the application window boundary before dragging
- Try moving the cursor more slowly
- Press `ESC` to cancel and retry

## Performance Notes

- Full screen capture on 4K displays may take 1-2 seconds
- Window capture is faster than full screen
- Large screenshots (4K+) may use significant memory
- File saving time depends on format and disk speed

## License

This project is provided as-is for personal and educational use.

## Author

Created with C# and Windows Forms, targeting .NET 8.0

## Version

2.1 - Smart Auto-Capture with Overlap Detection (December 2026)
- NEW: Fully automatic capture on scroll (no button clicks needed)
- NEW: Mouse wheel click to stop capturing
- NEW: Overlap detection removes duplicate content
- NEW: Smart stitching creates seamless tall composite
- Result: Single image taller than screen height

2.0 - Manual Scroll Capture (December 2026)
- Introduced interactive ScrollCaptureForm for scrollable window content
- User controls scrolling via mouse wheel
- Click to capture at each scroll position
- App stitches multiple captures into composite image
- Solves browser automation issues (DOCOVA, Chrome, Edge, etc.)

1.0 - Initial Release (December 2026)
