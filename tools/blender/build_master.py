"""Build the shared Blender scene (camera, lights, sprite collections) and save art/blender/master.blend.
Run: blender -b -P tools/blender/build_master.py   (or python3 with the bpy module). The .blend is generated and not
committed (art/blender/*.blend is git-ignored); model scripts add objects named <type>_<name>_<era> to the collections.
Same angle and light as the BLN1 sample (#584) so every asset shares one look (BLN6 #660)."""
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
COLLECTIONS = ("ships", "units", "buildings", "icons", "rig")


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 12
    scene.cycles.use_denoising = False
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.view_settings.view_transform = "Standard"
    cols = {}
    for name in COLLECTIONS:
        cols[name] = bpy.data.collections.new(name)
        scene.collection.children.link(cols[name])
    bpy.ops.object.camera_add(location=(2.8, -4, 2.7))
    cam = bpy.context.object
    cam.name = "rig_camera"
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 2.2
    cam.rotation_euler = (Vector((0, 0, 0.56)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam
    cols["rig"].objects.link(cam)
    scene.collection.objects.unlink(cam)
    for i, (loc, power, size) in enumerate([((2, -3, 4), 420, 3), ((-3, -1, 3), 230, 2)]):
        bpy.ops.object.light_add(type="AREA", location=loc)
        lamp = bpy.context.object
        lamp.name = f"rig_light{i}"
        lamp.data.energy, lamp.data.shape, lamp.data.size = power, "DISK", size
        lamp.rotation_euler = (-lamp.location).to_track_quat("-Z", "Y").to_euler()
        cols["rig"].objects.link(lamp)
        scene.collection.objects.unlink(lamp)
    return cols


if __name__ == "__main__":
    build()
    out = ROOT / "art" / "blender" / "master.blend"
    out.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(out))
    print("saved", out)
