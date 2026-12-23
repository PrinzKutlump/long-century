extends Node2D

# Neutral ground for all land (owner, 23 Dec 2026). The 415 province shapes cover only part of
# the world, so this is drawn under them: land with no province no longer reads as sea.
# Drawing only: it has no province ids, taps on it behave like sea, and the sim never sees it.

const LAND = preload("res://map/land.gd")

var mesh: ArrayMesh
var seams := PackedVector2Array()
var colour := Color.WHITE
var vertex_count := 0


func load_rings(rings: Array, ground: Color) -> void:
	colour = ground
	var vertices := PackedVector2Array()
	seams.clear()
	for ring: Array in rings:
		var outline := PackedVector2Array()
		for index in range(0, ring.size(), 2):
			outline.append(Vector2(ring[index], ring[index + 1]))
		if outline.size() < 3:
			continue
		vertices.append_array(LAND.triangles_for(outline))
		for index in outline.size():
			seams.append(outline[index])
			seams.append(outline[(index + 1) % outline.size()])
	vertex_count = vertices.size()
	mesh = null
	if vertex_count > 0:
		var arrays := []
		arrays.resize(Mesh.ARRAY_MAX)
		arrays[Mesh.ARRAY_VERTEX] = vertices
		mesh = ArrayMesh.new()
		mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	queue_redraw()


func _draw() -> void:
	if mesh == null:
		return
	draw_mesh(mesh, null, Transform2D.IDENTITY, colour)
	# Neighbouring outlines were simplified one by one; a one-pixel line closes the slivers.
	draw_multiline(seams, colour, -1.0)
