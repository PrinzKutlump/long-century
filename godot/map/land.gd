extends Node2D

# Vector land for the map (GD4). Province fills are one triangle mesh, so coasts and
# borders have no pixel steps at any zoom. The ID picture still answers taps.
# Lines are set in map pixels per screen pixel, so they keep the same width on screen.

const LIGHTEN := 0.32
# Kind from bake.py: "0" province line, "1" nation border, "2" coast. Drawn in this order.
const EDGE_STYLE := {
	"0": [Color(0.10, 0.09, 0.07, 0.35), 1.0],
	"1": [Color(0.10, 0.09, 0.07, 0.9), 2.0],
	"2": [Color(0.10, 0.09, 0.07, 0.8), 1.5],
}

var fill_owner := PackedInt32Array()
var fill_points: Array = []   # per province: PackedVector2Array of triangle corners
var palette: Array[Color] = []
var edge_points := {}
var selected := 0
var line_scale := 1.0
var mesh: ArrayMesh


func load_data(data: Dictionary) -> void:
	palette = []
	for hex in data.palette:
		palette.append(Color.html(hex))
	for fill in data.fills:
		var corners := PackedVector2Array()
		for ring in fill.rings:
			var outline := PackedVector2Array()
			for index in range(0, ring.size(), 2):
				outline.append(Vector2(ring[index], ring[index + 1]))
			if outline.size() < 3:
				continue
			var triangles := Geometry2D.triangulate_polygon(outline)
			for corner in triangles:
				corners.append(outline[corner])
		fill_owner.append(int(fill.o))
		fill_points.append(corners)
	for kind in EDGE_STYLE:
		var flat: Array = data.edges[kind]
		var pairs := PackedVector2Array()
		for index in range(0, flat.size(), 2):
			pairs.append(Vector2(flat[index], flat[index + 1]))
		edge_points[kind] = pairs
	_rebuild_mesh()


func set_selected(province: int) -> void:
	if province != selected:
		selected = province
		_rebuild_mesh()


# Called when the zoom changes: lines stay 1 to 2 screen pixels wide.
func set_zoom(zoom: float) -> void:
	line_scale = 1.0 / maxf(zoom, 0.0001)
	queue_redraw()


func _rebuild_mesh() -> void:
	var vertices := PackedVector2Array()
	var colours := PackedColorArray()
	for index in fill_points.size():
		var colour := palette[fill_owner[index]] if fill_owner[index] < palette.size() else Color.MAGENTA
		if index + 1 == selected:
			colour = colour.lerp(Color.WHITE, LIGHTEN)
		for corner in fill_points[index]:
			vertices.append(corner)
			colours.append(colour)
	var arrays := []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = vertices
	arrays[Mesh.ARRAY_COLOR] = colours
	mesh = ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	queue_redraw()


func _draw() -> void:
	if mesh != null:
		draw_mesh(mesh, null)
	for kind in EDGE_STYLE:
		var style: Array = EDGE_STYLE[kind]
		var points: PackedVector2Array = edge_points.get(kind, PackedVector2Array())
		if points.size() >= 2:
			draw_multiline(points, style[0], style[1] * line_scale)
