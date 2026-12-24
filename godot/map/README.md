# Province map prototype

The map shows the 415 real-geography 1836 shapes (`data/geo/provinces_1836_km.geojson`). `bake_shapes.py` writes a lossless 4096-pixel ID image (for taps), `vector.json` (smooth fills and classified borders), `province_index.json` (tag, owner, centre and sim id per shape) and `terrain.json`. Each shape takes the owner of its sim province through `data/geo/map_to_sim.csv`. The simulation still runs on the 184 sim provinces until the sim split (GIS2d).
`bake_partition.py` turns the shapes, the land and the filled gaps into one tiling and smooths each border once. `land.gd` builds the meshes once; `fill.gdshader` and `line.gdshader` colour them from a small owner table, so owner changes, selection and zoom rebuild nothing. All colours and widths are in `look.gd` (look "Night atlas", `docs/UI_DESIGN.md`).
`bake.py` is the old 184-province frame and is no longer run.

From the repo root with Pillow and the pinned Godot editor installed:

```sh
python3 godot/map/bake_shapes.py
godot --headless --path godot --editor --import
godot --headless --path godot --script res://map/check.gd
godot --path godot res://map/map.tscn
godot --path godot --script res://map/benchmark.gd
```

Drag to pan, pinch or use the mouse wheel to zoom, and tap to highlight a province.
The benchmark requires a display and logs frame times while driving both gestures.

Place names come from the baked `vector.json`: province names appear from 3x zoom, nation names sit on their capital. Labels hide while zooming and come back when the zoom settles, and a label that would touch one already drawn is skipped.

A line is a coast, a nation border, a province line or the player's gold outline according to the owners of its two sides now.

The debug APK bakes the map in CI (`godot.yml`) and opens it 0.8 s after the title.
The frame-rate readout is off (`SHOW_READOUT` in `map.gd`).

## Names, counters and side panels

Names are placed by `names.gd` (nation names, province names close up, no overlaps). Armies are counters; neighbouring armies of one nation share a counter until zoomed in, and the world view shows only the player's. A shell that covers the edges of the screen calls `map.set_view_insets(left, right)` so the camera centres in the open part.

`bake_gaps.py` colours owned land that no shape covers: in Europe by the neighbouring shape, elsewhere by where the old game's outlines (world.json) put it. Those edges are approximate. Unowned land is grey.

`stars.gd` draws a gold star on each capital its nation still holds. Houses and dashed railway lines are hidden
until the shell calls `map.set_buildings_shown(true)` (while the Economy page is open).
The terrain under the colours is baked by `terrain_bake.py` from the Natural Earth rasters: relief and natural
light in `shade.png` (8192 wide, compressed), natural
colour in `ground.png`, sea masks in `sea.png`; `fill.gdshader` and `sea.gdshader` colour them from `look.gd`.
Armies are a painted miniature (`art/army/`, coat coloured by nation) over a strength plate: gold edge yours, red an
enemy's, white others; fleets are the plate alone. A finger held still emits `province_held(id)` (round 7c).
