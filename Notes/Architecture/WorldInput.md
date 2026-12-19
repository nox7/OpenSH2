# Map pointer input

Each local player camera owns a WorldInputRouter for the lifetime of its map.
Main.WorldInput exposes that instance. The camera calls Sample in LateUpdate
after UI Toolkit dispatch. Other world tools should also call Sample in
LateUpdate before reading results. Multiple calls in a frame reuse the same
snapshot.

## Adding HUD elements

MapHud registers the document root once. Pickable descendants automatically
block world input, including children added after startup. Register and
unregister the document root for any additional independent panels.
Set picking-mode="Ignore" on transparent full-screen layout elements and
decorative overlays. Keep visible surfaces such as parchment pickable even
when they contain no buttons.

Use UI Toolkit events on the control itself. The router observes events in
the trickle-down phase without stopping them. It also checks pointer capture
and panel picking, so blank HUD surfaces and captured drags block world input.

## Adding world actions

Use Position in bottom-left screen pixels. Check AllowsWorldPointer before
hover or placement previews. Use WasPressed, IsHeld and WasReleased for left
(0), right (1) and middle (2) mouse gestures. Cancel pending actions if the
pointer becomes blocked. Crossing the HUD cancels a world gesture through
release. A UI press followed by a world release never commits a world action.
Keyboard shortcuts remain independent.

WorldInputValidation in Notes/tools exercises the routing rules against a
loaded HUD and a temporary additional panel element.
