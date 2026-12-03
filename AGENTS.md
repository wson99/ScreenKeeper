
# AGENTS.md

## Project summary

This repository contains `ScreenCapture`, a Windows Forms desktop application that captures:

- the primary screen;
- a user-drawn rectangle;
- a selected visible window;
- overlapping viewports of a scrollable window, stitched into one tall image.

The project is a small, dependency-free C# application targeting Windows and `.NET 8.0`.

Primary entry point:

- [Program.cs](./Program.cs) initializes Windows Forms and creates [MainForm.cs](./MainForm.cs).
- [ScreenCapture.csproj](./ScreenCapture.csproj) defines the WinExe, `net8.0-windows`, Windows Forms, and nullable settings.

Do not add web, server, database, or cross-platform dependencies unless the user explicitly requests them.

## Working instructions

- Prefer the smallest complete change that solves the requested behavior.
- Read the implementation before changing a capture workflow. Preserve existing behavior in unrelated capture modes.
- Keep the code simple and explicit. Do not introduce abstractions or framework dependencies for a small feature.
- Make behavior changes on Windows and in the main STA UI thread only.
- `System.Drawing`, `Graphics.CopyFromScreen`, P/Invoke calls, timers, and message filters are UI-sensitive. Verify dispatch and ownership assumptions before moving such work.
- Add or update tests only when a test project exists or the task warrants introducing a focused test project. There is currently no test project or test suite.
- Use `dotnet build --configuration Debug` and, when requested or before finishing substantive changes, `dotnet build --configuration Release`.
- Run the application manually on Windows for UI, capture, P/Invoke, scroll, and file-format behavior. `dotnet run --configuration Debug` is the normal local run command.
- Do not claim a visual or hardware-dependent behavior is verified unless it was actually exercised.

## Architecture and active files

### Main application flow

[MainForm.cs](./MainForm.cs) owns `_capturedImage` and coordinates all capture modes:

1. `CaptureFullScreen` captures `Screen.PrimaryScreen.Bounds`.
2. `CaptureRectangle` hides the main form, opens [RectangleSelectorForm.cs](./RectangleSelectorForm.cs), and captures the selected rectangle.
3. `CaptureWindow` hides the main form, opens [WindowSelectorForm.cs](./WindowSelectorForm.cs), obtains a window rectangle, and opens [SmartScrollCaptureForm.cs](./SmartScrollCaptureForm.cs).
4. The smart scroll capture dialog returns a copy of the stitched composite.
5. [ImagePreviewForm.cs](./ImagePreviewForm.cs) previews the bitmap and saves it to a user-selected directory.

Any change to window capture must follow this ownership chain:

`WindowSelectorForm -> MainForm -> SmartScrollCaptureForm -> ScrollStitcher -> MainForm -> ImagePreviewForm`

### Screen and rectangle capture

- Use `System.Drawing.Bitmap` and `Graphics.CopyFromScreen` for desktop pixel capture.
- Capture dimensions must be validated before allocating a bitmap.
- Rectangle coordinates are screen coordinates, not relative coordinates for the main form.
- Pressing Escape cancels rectangle selection.
- Always restore and show `MainForm` after a modal selection or capture dialog exits.
- Dispose replaced `_capturedImage` values before assigning a new bitmap.

### Window selection

[WindowSelectorForm.cs](./WindowSelectorForm.cs) enumerates visible windows through [NativeWindow.cs](./NativeWindow.cs).

- Only visible windows with non-empty titles belong in the list.
- Window titles longer than 60 characters must remain visibly truncated.
- Preserve handle and title pairing.
- `IntPtr.Zero` is an invalid selection.
- Refresh must clear stale handles and list entries before enumeration.

### Native interop

[NativeWindow.cs](./NativeWindow.cs) is the central location for:

- `user32.dll` P/Invoke declarations;
- `RECT`, scroll info, and input structs;
- scroll and Windows message constants;
- `EnumWindowsProc`.

Rules:

- Add P/Invoke declarations here rather than in form classes.
- Use exact Win32 struct layout and field types.
- Initialize `ScrollInfo.cbSize` and `fMask` as required by `GetScrollInfo`.
- Set `INPUT.type` consistently with the union being used.
- Check native call results and preserve current user-visible error handling.
- Do not use native methods to bypass normal Windows focus or mouse behavior unless the user asks for it.

### Smart scroll capture

[SmartScrollCaptureForm.cs](./SmartScrollCaptureForm.cs) is the active window-capture UI.

- The dialog starts periodic capture polling and reacts to mouse-wheel messages.
- The middle mouse button stops capture.
- The `Done Capturing` button ends capture successfully only after at least one composite exists.
- `Clear All` resets both the stitcher and UI state.
- `GetComposite()` must return a caller-owned copy.
- Remove or dispose message filters and timers on close.
- Window capture remains synchronous and STA-based.

Do not add browser automation, injected scrolling loops, or keyboard automation when the current manual/observed-scroll approach satisfies the request.

### Scroll stitching

[ScrollStitcher.cs](./ScrollStitcher.cs) is the active stitching implementation.

Responsibilities:

- receive captured viewport bitmaps;
- ignore static chrome/sidebars and scrollbar regions;
- align changing rows by shift and overlap;
- add only new content;
- keep static headers, toolbars, and footers from repeating;
- expose the caller-usable composite.

Rules:

- Preserve frame dimensions; `Add` must reject mismatched frames.
- `Add(Bitmap)` must not dispose the caller's frame.
- `ScrollStitcher.Dispose()` owns only `_composite`; caller-owned preview copies are separate.
- Pixel hashing and overlap detection must remain bounded and not mutate input bitmaps.
- Exceptions should be handled or reported; do not silently produce corrupt composites.
- When changing stitching algorithms, test uniform/header rows, moving content, static sidebars, scrollbars, identical frames, reverse scrolling, and one-frame captures.

### Preview and saving

[ImagePreviewForm.cs](./ImagePreviewForm.cs) owns preview and save-option UI.

- The default directory is `%USERPROFILE%\Pictures\Screenshots`.
- Create the destination directory before saving.
- Filename format: prefix, optional timestamp `yyyy-MM-dd_HH-MM-ss`, optional custom text, separated by underscores.
- Keep filename preview and saved filename in sync.
- Show a clear success or failure `MessageBox`.
- Preserve safe handling of invalid, blank, or unavailable paths.

The format ComboBox currently only displays options and does not control the output format. Until format support is implemented, the preview's filename stays `.png` and saving uses the bitmap's existing format behavior. Do not describe the ComboBox as functional format selection.

## Resource ownership and disposal

Resources are not garbage-collected promptly enough for this application to ignore.

- Dispose replaced `Bitmap` instances.
- Use `using` for temporary `Graphics` objects and temporary capture bitmaps.
- Do not pass a bitmap to a dialog and let the dialog dispose an image still owned by `MainForm` unexpectedly.
- The preview's `_image` disposal on cancel must remain separate from the caller's `_capturedImage`.
- Stop timers and remove `IMessageFilter` implementations before/while closing capture forms.
- Native `GetWindowDC` handles must be paired with `ReleaseDC`, although the active capture path currently uses `Graphics.CopyFromScreen`.
- In `try/catch/finally`, preserve cleanup for newly created bitmaps and graphics objects.

## Legacy and disconnected code

Treat these files as historical or prototype code unless the user explicitly asks to activate or remove them:

- [ScrollCaptureForm.cs](./ScrollCaptureForm.cs): manual position-capture prototype.
- [PostProcessingForm.cs](./PostProcessingForm.cs): disconnected crop/post-processing prototype.
- [CreateCompositeFromCaptures](./MainForm.cs), [CreateSmartCompositeFromCaptures](./MainForm.cs), and similar dead stitching helpers in `MainForm.cs`.

Do not refactor or update those files solely because an active class has changed. Do not integrate them without checking UI ownership and duplicate bitmap lifetimes.

The repository documentation includes multiple versions and workflows. When documentation conflicts with the implementation, follow the active implementation and update directly relevant documentation after the code change.

## Error handling and UI conventions

- Show errors with `MessageBox` and a specific title such as `"Error"` or `"Capture Error"`.
- For invalid user choices, use warnings and return to the existing form without crashing.
- Capture failures should not leave the main form hidden.
- Saving failures should leave the preview open or otherwise give the user a retry path.
- Use nullable types enabled by the project and avoid `null!` for newly written logic.
- Prefer `DialogResult` and modal form results for workflow completion.
- Preserve existing user-facing strings unless the task explicitly changes UX copy.

## UI implementation conventions

- Forms are mostly constructed programmatically, not with Designer files.
- Use descriptive control names only where controls are looked up by name.
- Keep layouts explicit and fixed unless making a UI layout change.
- Use `Form.StartPosition`, `FormBorderStyle`, and `TopMost` consistently with existing modal workflow forms.
- `Escape` handling belongs in rectangle selection.
- Middle mouse capture stop belongs in the smart scroll message filter.

## Known implementation risks

Before changing these areas, inspect the actual call path:

- `MainForm.SaveButton_Click` uses a different save dialog from `ShowPreviewDialog`; the save button is only enabled after preview save.
- Format selection in `ImagePreviewForm` is not wired to encoder selection.
- `_capturedImage` lifetime can interact with preview form disposal.
- The smart stitcher contains complex row/strip matching and should not be rewritten by first plausible implementation.
- Polling plus mouse-wheel capture can capture duplicate or partially rendered frames.
- `Graphics.CopyFromScreen` can capture only pixels visible on the desktop and is sensitive to DPI, monitor layout, window bounds, occlusion, and minimized windows.
- Multi-monitor rectangle and window bounds may extend outside `Screen.PrimaryScreen`; validate bounds before capture.
- The project has no automated tests and no CI configuration.

## Change checklist

For every change:

1. Identify the active files and all caller paths affected.
2. Check bitmap ownership and timer/message-filter cleanup.
3. Preserve full-screen and rectangle behavior unless that area is requested.
4. Build the project with the targeted configuration.
5. Manually test the relevant capture mode on Windows.
6. Update directly relevant documentation only; do not rewrite historical version documents.

For capture/stitching changes, add a focused self-check or testable helper before relying on an unverified algorithm. Minimum edge cases:

- zero captures;
- one frame;
- identical frames;
- partially overlapping frames;
- static header and footer;
- mismatched dimensions;
- reverse or interrupted scrolling.
