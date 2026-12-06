# Province map prototype

The preview uses the 184 province paths and starting owners in `data/world/world.json`.
The baker writes a lossless 4096-pixel ID image (for taps) and `vector.json` (smooth province fills and classified borders, GD4). It uses the existing
geometry until the GIS work supplies a replacement province-ID image.

From the repo root with Pillow and the pinned Godot editor installed:

```sh
python3 godot/map/bake.py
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
Test builds show the frame rate and the tapped province's tag in the top-left corner,
for the Galaxy A56 phone test (GD5). Release builds hide that readout.
