# Multi-Monitor Canvas Design

## Goal

Support displaying desktop canvas panels on multiple monitors. The first multi-monitor version uses independent canvas regions per display rather than one continuous cross-monitor canvas.

## Confirmed Scope

- Each monitor has its own logical workspace region.
- A canvas can be moved to any monitor.
- A canvas belongs to one monitor at a time and is clamped inside that monitor.
- Canvases do not intentionally span multiple monitors in this version.
- Existing single-monitor data defaults to the primary monitor.

## Architecture

Add a display topology service that reads the current Windows display set, including bounds, primary status, and a stable display identifier when available.

The WPF desktop host should cover the virtual desktop so users can drag canvases between monitors. Layout decisions remain partitioned by monitor: each canvas is associated with one display, and movement, collision checks, initial placement, and boundary clamping use that display's bounds.

The existing single-window host is preferred over creating one window per monitor because it keeps desktop embedding and interaction routing closer to the current architecture. If virtual-desktop embedding proves unavailable on a machine, the app should fall back to the current normal-window behavior.

## Data Model

Persist a display ownership field for each canvas, such as `ScreenId`.

Loading rules:

- If a saved canvas has a display id that exists now, restore it to that display.
- If the display id is missing, empty, or no longer connected, assign the canvas to the primary display.
- Clamp restored rectangles into the assigned display bounds.

Existing JSON data remains usable because missing display ownership means primary display.

## Movement And Layout

During drag, resize, and scale operations:

- Compute the proposed canvas rectangle.
- Select the target display from the proposed rectangle's center point.
- Use that display's bounds as the workspace rectangle for layout constraints.
- Run collision checks only against canvases assigned to the same display.
- Apply the resulting rectangle and update the canvas display ownership when the center moves to another display.

This allows moving canvases between monitors while keeping each canvas fully inside one monitor after layout resolution.

## Error Handling

- If display enumeration fails, use the current primary-monitor behavior.
- If only one display is available, behavior matches the current single-monitor version.
- If a saved display no longer exists, migrate affected canvases to the primary display.
- If desktop-layer embedding cannot cover the virtual desktop, use the existing fallback window path and visible feedback.

## Testing

Automated tests should cover:

- Selecting a display by rectangle center.
- Moving a canvas from one display to another updates display ownership.
- Missing display ownership defaults to primary display.
- Disconnected display ownership migrates to primary display.
- Canvases on different displays do not collide with each other.

Manual verification should cover:

- Start the app with two monitors attached.
- Add a canvas on the primary monitor.
- Drag it to the secondary monitor and confirm it stays there.
- Restart the app and confirm the canvas restores to the secondary monitor.
- Move canvases on separate monitors and confirm they do not block each other.
- Disconnect a monitor and confirm its canvases remain accessible on the primary monitor.
