"""Render an original, transparent infantry counter with Blender's CPU renderer."""
import sys

import bpy
from mathutils import Vector

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.samples = 12
scene.cycles.use_denoising = False
scene.render.resolution_x = scene.render.resolution_y = 144
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.color_mode = "RGBA"
scene.render.filepath = sys.argv[sys.argv.index("--") + 1]


def cylinder(name, radius, depth, z, color, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=radius, depth=depth, location=(0, 0, z))
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*color, 1)
    obj.data.materials.append(material)
    bevel = obj.modifiers.new("Rounded edges", "BEVEL")
    bevel.width = 0.03
    bevel.segments = 2


cylinder("Brass base", 0.85, 0.18, 0.09, (0.44, 0.26, 0.09))
cylinder("Blue uniform", 0.44, 0.72, 0.52, (0.04, 0.10, 0.23), (1, 0.65, 1))
cylinder("Face", 0.22, 0.30, 0.99, (0.54, 0.32, 0.19))
cylinder("Shako", 0.25, 0.24, 1.23, (0.035, 0.027, 0.02))
cylinder("Brass plate", 0.25, 0.05, 1.14, (0.56, 0.32, 0.10))
bpy.ops.object.camera_add(location=(2.8, -4, 2.7))
scene.camera = bpy.context.object
scene.camera.rotation_euler = (Vector((0, 0, 0.56)) - scene.camera.location).to_track_quat("-Z", "Y").to_euler()
scene.camera.data.type = "ORTHO"
scene.camera.data.ortho_scale = 2.20
for location, power, size in [((2, -3, 4), 420, 3), ((-3, -1, 3), 230, 2)]:
    bpy.ops.object.light_add(type="AREA", location=location)
    lamp = bpy.context.object
    lamp.data.energy, lamp.data.shape, lamp.data.size = power, "DISK", size
    lamp.rotation_euler = (-lamp.location).to_track_quat("-Z", "Y").to_euler()

bpy.ops.render.render(write_still=True)
