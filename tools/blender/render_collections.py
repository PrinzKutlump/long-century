"""Render every object of each sprite collection in the open .blend to a transparent PNG (BLN6 #660).
Run: blender -b art/blender/master.blend -P tools/blender/render_collections.py -- <out folder>
Collections are named ships, units, buildings, icons; objects are named <type>_<name>_<era> (docs/ASSETS.md).
The scene needs a camera; lights and the camera live outside those collections. Then run tools/assets_register.py."""
import sys
from pathlib import Path

import bpy

SIZE = {"ships": 192, "units": 144, "buildings": 192, "icons": 216}
VIEW = {"ships": 4.4, "units": 2.2, "buildings": 3.2, "icons": 2.2}  # orthographic frame width per collection
PREFIX = {"ships": "ship_", "units": "unit_", "buildings": "bld_", "icons": "icon_"}
out = Path(sys.argv[sys.argv.index("--") + 1])
out.mkdir(parents=True, exist_ok=True)
scene = bpy.context.scene
if scene.camera is None:
    raise SystemExit("master.blend needs a camera")
scene.render.film_transparent = True
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
cols = [bpy.data.collections[n] for n in SIZE if n in bpy.data.collections]
everything = [o for c in cols for o in c.all_objects]
for col in cols:
    for obj in sorted((o for o in col.objects if o.parent is None), key=lambda o: o.name):
        if not obj.name.startswith(PREFIX[col.name]):
            raise SystemExit(f"{obj.name}: objects in {col.name} must start with {PREFIX[col.name]}")
        shown = {obj, *obj.children_recursive}
        for other in everything:
            other.hide_render = other not in shown
        scene.render.resolution_x = scene.render.resolution_y = SIZE[col.name]
        scene.camera.data.ortho_scale = VIEW[col.name]
        scene.render.filepath = str(out / f"{obj.name}.png")
        bpy.ops.render.render(write_still=True)
        print("rendered", obj.name)
