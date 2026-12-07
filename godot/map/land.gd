extends Node2D

# Vector land for the map (GD4). Province fills are one triangle mesh, so coasts and
# borders have no pixel steps at any zoom. The ID picture still answers taps.
# Lines are set in map pixels per screen pixel, so they keep the same width on screen.

const LIGHTEN := 0.32
# Label sizes in screen pixels (GD4). Names are map data, so they are not string-table text.
const NATION_PX := 15.0
const PROVINCE_PX := 11.0
const PROVINCE_LABEL_DETAIL := 3.0
const INK := Color(0.10, 0.09, 0.07, 0.95)
const HALO := Color(1.0, 1.0, 1.0, 0.85)
# Kind from bake_shapes.py: "0" province line, "1" nation border, "2" coast. Drawn in this order.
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
var labels: Array = []
var relief: Texture2D
var relief_size := Vector2.ZERO
var labels_on := true  # off while zooming; names come back once the zoom settles
var label_generation := 0
var width_cache := {}  # font size -> label widths, so zooming does not re-measure text
var detail := 1.0  # zoom relative to the fit-to-screen zoom; province names appear from 3x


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
	labels = data.get("labels", [])
	_rebuild_mesh()


func set_selected(province: int) -> void:
	if province != selected:
		selected = province
		_rebuild_mesh()


# Relief is a land-only overlay; it fades in as the player zooms past the fit view (GD4).
func set_relief(texture: Texture2D, map_size: Vector2) -> void:
	relief = texture
	relief_size = map_size
	queue_redraw()


# Called when the zoom changes: lines and labels keep their size on screen.
func set_zoom(zoom: float, fit: float = 1.0) -> void:
	line_scale = 1.0 / maxf(zoom, 0.0001)
	detail = zoom / maxf(fit, 0.0001)
	# Text is the costly part of a redraw, so hide it during a pinch and show it 0.15 s after.
	labels_on = false
	label_generation += 1
	var generation := label_generation
	get_tree().create_timer(0.15).timeout.connect(func() -> void:
		if generation == label_generation:
			labels_on = true
			queue_redraw())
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
	if relief != null:
		var fade := clampf((detail - 1.0) / 2.0, 0.0, 1.0)
		if fade > 0.0:
			draw_texture_rect(relief, Rect2(Vector2.ZERO, relief_size), false, Color(1, 1, 1, fade))
	for kind in EDGE_STYLE:
		var style: Array = EDGE_STYLE[kind]
		var points: PackedVector2Array = edge_points.get(kind, PackedVector2Array())
		if points.size() >= 2:
			draw_multiline(points, style[0], style[1] * line_scale)
	_draw_labels()


# Nation names first, then province names when zoomed in. A label that would touch one
# already drawn is skipped, so the map never shows overlapping text.
func _draw_labels() -> void:
	if not labels_on:
		return
	var font := ThemeDB.fallback_font
	var zoom := 1.0 / line_scale
	var placed: Array[Rect2] = []
	for kind in [1, 0]:
		if kind == 0 and detail < PROVINCE_LABEL_DETAIL:
			continue
		var font_size := roundi((NATION_PX if kind == 1 else PROVINCE_PX) / zoom)
		if not width_cache.has(font_size):
			var widths := []
			for label in labels:
				widths.append(font.get_string_size(label.t, HORIZONTAL_ALIGNMENT_LEFT, -1, font_size).x)
			width_cache[font_size] = widths
		var widths: Array = width_cache[font_size]
		for index in labels.size():
			var label = labels[index]
			if int(label.k) != kind:
				continue
			var text: String = label.t
			var width: float = widths[index]
			var at := Vector2(float(label.x), float(label.y))
			var box := Rect2(Vector2(at.x - width * 0.5, at.y - font_size), Vector2(width, font_size * 1.2))
			var screen_box := Rect2(box.position * zoom, box.size * zoom)
			var clash := false
			for other in placed:
				if other.intersects(screen_box):
					clash = true
					break
			if clash:
				continue
			placed.append(screen_box)
			var baseline := Vector2(at.x - width * 0.5, at.y + font_size * 0.35)
			draw_string_outline(font, baseline, text, HORIZONTAL_ALIGNMENT_LEFT, -1, font_size, 3, HALO)
			draw_string(font, baseline, text, HORIZONTAL_ALIGNMENT_LEFT, -1, font_size, INK)
