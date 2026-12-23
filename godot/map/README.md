# Province map prototype

The map shows the 415 real-geography 1836 shapes (`data/geo/provinces_1836_km.geojson`). `bake_shapes.py` writes a lossless 4096-pixel ID image (for taps), `vector.json` (smooth fills and classified borders), `province_index.json` (tag, owner, centre and sim id per shape) and `terrain.json`. Each shape takes the owner of its sim province through `data/geo/map_to_sim.csv`. The simulation still runs on the 184 sim provinces until the sim split (GIS2d).
Below 3x zoom the overview shows the same IDs at half width, coloured on screen by `overview.gdshader` from a live owner table, so owners can change in play. Borders and coasts are found from neighbouring pixels. Call `map.change_owner(id, owner)` when ownership changes. Above 3x the vector land takes over.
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

Borders are classified from the ID picture: a segment with ocean on one side is a coast, a segment between two nations is a nation border, and the rest are province lines.

The debug APK bakes the map in CI (`godot.yml`) and opens it 0.8 s after the title.
The frame-rate readout is off (`SHOW_READOUT` in `map.gd`).

The map copies the old game's parchment look: `bake_shapes.py` tints the fill colours and writes all land
outlines (`vector.json` "land", drawn by `backdrop.gd`) so land with no province is not sea. Nation names
use Cinzel, province names Libre Caslon (placed by `names.gd`: one kind at a time, no overlaps), and armies are numbered badges. `bake_gaps.py` gives European land that no shape covers to the neighbouring shape. The relief overlay is not drawn.

## Land the shapes miss, names and thin lines (23 Dec 2026)

- `bake_gaps.py` colours owned land that no shape covers: in Europe by the neighbouring shape, elsewhere by
  where the old game's outlines (world.json) put it. Those edges are approximate. Unowned land stays pale.
- A nation name is only drawn on that nation's own land (`tests/map_names_test.gd`).
- While fingers move, border lines are one pixel wide; full width returns when the gesture ends.
