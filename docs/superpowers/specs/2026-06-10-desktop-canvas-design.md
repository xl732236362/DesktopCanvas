# Desktop Canvas Design

## Goal

Build a Windows 11 desktop application that adds editable canvas panels directly onto the desktop, similar to desktop organizer panels. The first version targets the primary monitor and prioritizes the desktop-layer behavior over multi-monitor support.

## User-Confirmed Scope

- Use C# WPF with Win32 P/Invoke.
- Embed the host window into the desktop WorkerW/Progman layer.
- Support only the primary monitor in version 1.
- Persist canvas layout, text, font size, and text color locally.
- Include a normal-window fallback for debugging and compatibility.

## Non-Goals For Version 1

- Multi-monitor layout.
- Cloud sync.
- Rich text editing beyond one font size and one text color per canvas.
- Images, files, or widgets inside canvases.
- Official Windows Widgets integration.

## Architecture

The app has a WPF shell process with a transparent host window sized to the primary screen. A Win32 desktop host service locates the desktop WorkerW window and reparents the WPF window handle into that layer. If embedding fails, the app falls back to a borderless normal WPF window and shows a tray notification.

Main components:

- `DesktopHostService`: finds Progman/WorkerW, embeds the WPF host window, and retries after Explorer changes.
- `CanvasWorkspaceView`: full-screen transparent WPF surface that contains all canvas panels.
- `CanvasPanelView`: editable, draggable, resizable canvas panel.
- `CanvasLayoutService`: snap, collision, boundary, and resize constraints.
- `CanvasStore`: JSON persistence for canvas state.
- `TrayService`: tray menu for add canvas, show or hide editing, reload desktop host, and exit.

## Desktop Layer Behavior

On startup, the app creates the host window and attempts to attach it to the desktop WorkerW layer. The target behavior is that canvases remain visible as desktop content when the user presses `Win + D`.

Because WorkerW/Progman attachment is not an official stable application surface, the app treats it as best effort:

- Retry embedding during startup.
- Provide a tray command to reload desktop embedding.
- Detect Explorer restart by periodically validating the parent window handle.
- Keep a fallback normal window mode if WorkerW cannot be found.

The host window is transparent outside canvas panels. It should not draw a full-screen background.

## Interaction Modes

Version 1 uses an editing-first model:

- Canvas panels receive pointer and keyboard input.
- The transparent host area does not intentionally block desktop interactions.
- A tray command can hide all canvases or exit the application.

A future version may add a pass-through mode where panels become non-interactive until editing is re-enabled.

## Canvas Behavior

Each canvas has:

- Unique id.
- X and Y position in primary-screen logical pixels.
- Width and height.
- Text content.
- Font size.
- Text color.

Supported operations:

- Add a new canvas from the tray menu or workspace command.
- Delete the selected canvas.
- Move a canvas by dragging its header or body outside the text editing area.
- Resize using edges and corners.
- Overall scale using a dedicated scale handle or command that changes both width and height proportionally.
- Edit text directly inside the canvas.
- Copy, paste, and modify text using normal text box behavior.

Text wraps automatically within the current canvas width. Resizing the canvas reflows text.

## Snap And Collision Rules

The workspace keeps canvases inside the primary screen bounds and prevents overlap.

During move:

- Snap to screen edges when within the snap threshold.
- Snap to other canvas edges when within the snap threshold.
- If a proposed move overlaps another canvas, clamp to the nearest legal position before applying it.

During resize:

- Enforce minimum width and height.
- Keep the canvas inside the primary screen bounds.
- Prevent the resized rectangle from overlapping other canvases.
- If the requested resize would overlap, shrink or stop at the nearest legal edge.

Initial constants:

- Snap threshold: 10 logical pixels.
- Minimum canvas size: 160 x 100 logical pixels.
- Default canvas size: 320 x 200 logical pixels.

## Visual Design

Canvases should feel like quiet desktop utility panels rather than a decorative app surface.

Initial panel style:

- Light translucent fill.
- Subtle border.
- Compact toolbar shown on hover or selection.
- Resize handles visible when selected.
- Text area fills the remaining panel area.

Toolbar commands:

- Delete.
- Increase font size.
- Decrease font size.
- Text color picker with a small fixed palette.

## Persistence

State is saved to a JSON file under the user's local app data folder:

`%LOCALAPPDATA%\DesktopCanvas\canvases.json`

The app saves:

- On canvas add or delete.
- After move or resize completes.
- After text or style changes, debounced to avoid writing on every keystroke.

On startup:

- Load saved canvases if the file exists and is valid.
- If the file is missing or empty, start with no canvases.
- If the file is invalid, rename it with a `.corrupt` suffix and start empty.

## Error Handling

- If WorkerW embedding fails, continue in fallback window mode.
- If JSON loading fails, preserve the corrupt file and start empty.
- If saving fails, keep running and show a tray notification.
- If Explorer restarts, attempt to re-embed without losing in-memory canvas state.

## Testing

Manual verification for version 1:

- Start app on Windows 11.
- Add, delete, move, resize, and scale canvases.
- Confirm snap to screen and canvas edges.
- Confirm canvases cannot overlap after move or resize.
- Edit, copy, paste, and wrap text.
- Change font size and text color.
- Restart app and confirm state restores.
- Press `Win + D` and confirm target desktop behavior.
- Restart Explorer and confirm re-embed or fallback behavior.

Automated tests:

- Unit tests for rectangle snapping, boundary clamping, collision prevention, and persistence model serialization.
- View logic remains thin so most behavior can be tested outside WPF where possible.
