# Screen Capture Tool - User Manual

## Overview

Screen Capture Tool is a Windows desktop application for capturing:

- the full primary screen;
- a user-selected rectangular area;
- a selected visible window;
- multiple overlapping viewports from a scrollable window and combining them into one tall image.

The application is a Windows Forms program for Windows 10 or Windows 11 with the .NET 8.0 runtime.

## Getting Started

### Starting the Application

From the project directory, run:

```powershell
dotnet run --configuration Debug
```

To run an existing build:

```powershell
.\bin\Debug\net8.0-windows\ScreenCapture.exe
```

The main window contains:

- a **Capture Mode** dropdown;
- a **Capture** button;
- a **Save** button.

The Save button becomes available after a preview save succeeds.

## Capture Modes

Select a mode from **Capture Mode**, then click **Capture**.

### Full Screen

1. Select **Full Screen**.
2. Click **Capture**.
3. The application captures the bounds of the primary screen.
4. The image preview opens.

This mode captures only the primary screen. It does not select among multiple monitors.

### Rectangle

1. Select **Rectangle**.
2. Click **Capture**.
3. The main window hides and a full-screen selection overlay appears.
4. Press and hold the mouse button.
5. Drag around the area to capture.
6. Release the mouse button.

The selected area must have both width and height. A zero-size or accidental click cancels the selection.

Press **Escape** at any time during rectangle selection to cancel.

After a successful selection:

1. The main window is restored.
2. The image preview opens.

If rectangle selection is cancelled, the main window is restored without replacing the current captured image.

### Window

1. Select **Window**.
2. Click **Capture**.
3. The main window hides.
4. The window-selection dialog displays visible windows that have titles.
5. Select a window.
6. Click **Capture Selected**, or double-click the window title.

Window titles longer than 60 characters are shortened and shown with `...`. The Refresh button reloads the list and removes stale entries.

Choose **Cancel** to close the window-selection dialog without capturing.

## Smart Scroll Capture

The smart scroll workflow creates a tall image from several overlapping viewports.

### Capturing

1. Select a target window and confirm the selection.
2. The **Smart Scroll Capture** dialog opens.
3. Scroll the target window using the mouse wheel.
4. Keep the target window in front while scrolling.
5. The application captures periodically and when mouse-wheel activity is detected.

The dialog displays:

- capture status;
- the number of source positions;
- the current composite height;
- an estimated duplicate height;
- a preview of the stitched composite.

The preview updates as new content is added. Static toolbars, headers, sidebars, and scrollbars are treated specially by the stitching algorithm.

### Stopping Capture

Use either method:

- click the **DONE CAPTURING** button; or
- click the middle mouse wheel while capture is active.

Capture must contain at least one composite before it can finish. If no capture is available, a warning is shown and capture remains active.

### Clearing Captures

Click **Clear All** to:

- discard the stitched composite;
- reset the stitcher;
- reset the status and preview.

Start scrolling again to create a new capture.

### Window Capturing Tips

- Scroll slowly enough for the target window to finish rendering.
- Keep the target window visible and unobstructed.
- Avoid scrolling horizontally unless the selected content is expected to support it.
- Use Clear All if the result contains duplicated or unrelated content.
- Use it only on a desktop session where mouse-wheel and window-focus behavior can be observed.

## Preview and Saving

After full-screen, rectangle, or window capture completes, the **Image Preview & Save Options** dialog opens.

The left side shows a zoomed preview. The right side contains the save options.

### Save Location

The default location is:

```text
%USERPROFILE%\Pictures\Screenshots
```

To change it:

1. Click **Browse...**.
2. Select a folder.
3. Confirm the selection.

The destination directory is created automatically when saving, if it does not already exist.

### Filename

Enter:

- **Filename Prefix**: the leading name, for example `Screenshot`;
- **Include Date/Time**: include `yyyy-MM-dd_HH-mm-ss`;
- **Custom Text**: optional text, for example `report` or `final`.

The preview updates as settings change.

Examples:

```text
Screenshot_2026-12-02_15-13-49.png
Screenshot_2026-12-02_15-13-49_report.png
Screenshot_report.png
```

The final filename always ends in `.png` in the active preview implementation.

### Image Format

The format list includes PNG, JPEG, BMP, GIF, and TIFF, but it does not currently control the saved file format.

The application currently saves `.png` files and uses the existing bitmap save behavior. Until format support is fully implemented, choose PNG for predictable results.

### Saving

1. Review the filename and full path.
2. Click **Save Image**.

A success message shows the saved path. A failure message explains the error and leaves the preview available for a retry.

To close without saving, click **Cancel**.

## Main Window Save Button

The main window's Save button opens a separate save-file dialog.

It becomes enabled after an image has already been saved through the preview dialog. When enabled:

1. Click **Save**.
2. Choose a filename and location.
3. Confirm the save operation.

The standard save dialog can expose format filters, but capture work should use the preview workflow for consistent filename and directory handling.

## Keyboard and Mouse Controls

| Control | Action |
|---|---|
| Escape | Cancel rectangle selection |
| Double-click window title | Select and capture the window |
| Mouse wheel | Scroll and trigger smart window capture |
| Middle mouse button | Finish smart scroll capture |

## Error and Warning Messages

The application reports capture and save problems with Windows message boxes:

- **No Selection**: no window or rectangle was selected;
- **No Captures**: smart scroll capture has no composite;
- **Capture Error**: a pixel capture operation failed;
- **Invalid Filename**: the generated filename is blank;
- **Save failure**: the destination could not be written.

If a capture or save fails, keep the relevant dialog open or restore the main window before retrying.

## Troubleshooting

### The application will not start

- Verify that the .NET 8.0 runtime or SDK is installed.
- Build with `dotnet build --configuration Debug`.
- Run the executable on Windows rather than through a non-Windows desktop environment.

### A rectangular capture is incorrect

- Check that the mouse button is released after a complete drag.
- Avoid starting or ending with no width or height.
- Press Escape and retry.
- On multiple-monitor systems, verify that the rectangle remains inside visible screen bounds.

### A selected window is missing

- Click Refresh.
- Confirm that the window is open and visible.
- Confirm that the window has a non-empty title.
- Restore or bring the window to the foreground.

### Smart stitching is missing content

- Scroll more slowly.
- Allow the target window time to render before continuing.
- Confirm that the target window remains visible and not covered.
- Clear All and restart the capture.
- Avoid fast animated content that changes constantly.

### Smart stitching repeats content

- Use shorter scroll steps.
- Keep the viewport position stable between scroll movements.
- Use Clear All and recapture if the result is unusable.

### The saved image is in the wrong format

- The format selector is currently not connected to image encoding.
- All preview saves use the `.png` filename and bitmap save behavior.

### A save operation fails

- Confirm that the destination folder is writable.
- Remove an existing file that cannot be replaced.
- Browse to a known location such as the Pictures or Documents folder.
- Retry after checking disk space and permissions.

## Limitations

- The full-screen mode captures only `Screen.PrimaryScreen`.
- Rectangle captures depend on Windows screen coordinates and display layout.
- Window capture depends on the selected window remaining visible.
- Smart capture uses manual scrolling and observed mouse-wheel activity; it does not inject a continuous scroll loop.
- The stitcher can be affected by animations, changing toolbars, dialogs, and partially rendered content.
- Format selection is display-only until encoder support is implemented.
- There is currently no automated test suite or CI configuration.
