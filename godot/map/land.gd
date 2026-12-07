extends Node2D

# Vector land for the map (GD4). Province fills are triangle meshes, so coasts and
# borders have no pixel steps at any zoom. The ID picture still answers taps.
# Lines are set in map pixels per screen pixel, so they keep the same width on screen.
# GIS2f: the map is cut into square tiles and only tiles near the screen are drawn, so
# the 415 shapes cost no more per frame than the part of the map the player can see.

const LIGHTEN := 0.32
const TILE := 512.0  # map pixels per tile side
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
var fill_tile_members: Array = []  # per tile: PackedInt32Array of province indices
var tile_meshes: Array = []   # per tile: ArrayMesh, or null when the tile has no land
var edge_tiles := {}          # kind -> per tile: PackedVector2Array of segment end pairs
var tile_cols := 0
var tile_rows := 0
var palette: Array[Color] = []
var selected := 0
var line_scale := 1.0
var labels: Array = []
var relief: Texture2D
var relief_size := Vector2.ZERO
var overview_picture: Texture2D  # owner fills, nation borders and coasts, pre-drawn; shown below 3x zoom
var overview_size := Vector2.ZERO
var selected_mesh: ArrayMesh  # the tapped province, drawn over the overview picture
var labels_on := true  # off while zooming; names come back once the zoom settles
var label_generation := 0
var width_cache := {}  # font size -> label widths, so zooming does not re-measure text
var detail := 1.0  # zoom relative to the fit-to-screen zoom; province names appear from 3x


func load_data(data: Dictionary) -> void:
	palette = []
	for hex in data.palette:
		palette.append(Color.html(hex))
	var extent := Vector2.ZERO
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
		for corner in corners:
			extent = extent.max(corner)
	tile_cols = int(ceil(extent.x / TILE)) + 1
	tile_rows = int(ceil(extent.y / TILE)) + 1
	# Plain arrays here: appending to a packed array held inside another array would be lost.
	fill_tile_members = []
	for _tile in tile_cols * tile_rows:
		fill_tile_members.append([])
	for index in fill_points.size():
		var corners: PackedVector2Array = fill_points[index]
		if corners.is_empty():
			continue
		for tile in _tiles_in(_bounds(corners)):
			fill_tile_members[tile].append(index)
	# A border segment goes to the tile of its midpoint; the drawing reaches one tile further,
	# so a segment that crosses into the screen is never missed and is never drawn twice.
	for kind in EDGE_STYLE:
		var flat: Array = data.edges[kind]
		var buckets: Array = []
		for _tile in tile_cols * tile_rows:
			buckets.append([])
		for index in range(0, flat.size(), 4):
			var start := Vector2(flat[index], flat[index + 1])
			var end := Vector2(flat[index + 2], flat[index + 3])
			var bucket: Array = buckets[_tile_of((start + end) * 0.5)]
			bucket.append(start)
			bucket.append(end)
		var packed_buckets: Array = []
		for bucket in buckets:
			packed_buckets.append(PackedVector2Array(bucket))
		edge_tiles[kind] = packed_buckets
	labels = data.get("labels", [])
	_rebuild_mesh()


func set_selected(province: int) -> void:
	if province != selected:
		selected = province
		_rebuild_mesh()
		_rebuild_selected()


# The overview picture has no highlight, so the tapped province is drawn on top of it.
func _rebuild_selected() -> void:
	selected_mesh = null
	if selected < 1 or selected > fill_points.size() or fill_points[selected - 1].is_empty():
		return
	var index := selected - 1
	var colour := palette[fill_owner[index]].lerp(Color.WHITE, LIGHTEN)
	var vertices: PackedVector2Array = fill_points[index]
	var colours := PackedColorArray()
	for _corner in vertices:
		colours.append(colour)
	var arrays := []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = vertices
	arrays[Mesh.ARRAY_COLOR] = colours
	selected_mesh = ArrayMesh.new()
	selected_mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)


# Relief is a land-only overlay; it fades in as the player zooms past the fit view (GD4).
func set_relief(texture: Texture2D, map_size: Vector2) -> void:
	relief = texture
	relief_size = map_size
	queue_redraw()


func set_overview(texture: Texture2D, map_size: Vector2) -> void:
	overview_picture = texture
	overview_size = map_size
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


func _tile_of(point: Vector2) -> int:
	var col := clampi(int(point.x / TILE), 0, tile_cols - 1)
	var row := clampi(int(point.y / TILE), 0, tile_rows - 1)
	return row * tile_cols + col


func _tiles_in(box: Rect2) -> Array:
	var first_col := clampi(int(box.position.x / TILE), 0, tile_cols - 1)
	var last_col := clampi(int(box.end.x / TILE), 0, tile_cols - 1)
	var first_row := clampi(int(box.position.y / TILE), 0, tile_rows - 1)
	var last_row := clampi(int(box.end.y / TILE), 0, tile_rows - 1)
	var tiles := []
	for row in range(first_row, last_row + 1):
		for col in range(first_col, last_col + 1):
			tiles.append(row * tile_cols + col)
	return tiles


func _bounds(points: PackedVector2Array) -> Rect2:
	var low := points[0]
	var high := points[0]
	for point in points:
		low = low.min(point)
		high = high.max(point)
	return Rect2(low, high - low)


# Tiles under the screen, with one tile of margin for borders that start just off screen.
func _tiles_on_screen() -> Array:
	if tile_cols == 0:
		return []
	var inverse := get_global_transform().affine_inverse()
	var view := get_viewport_rect()
	var low := Vector2(INF, INF)
	var high := Vector2(-INF, -INF)
	for corner in [view.position, Vector2(view.end.x, view.position.y), view.end, Vector2(view.position.x, view.end.y)]:
		var point: Vector2 = inverse * corner
		low = low.min(point)
		high = high.max(point)
	var first_col := clampi(int(floor(low.x / TILE)) - 1, 0, tile_cols - 1)
	var last_col := clampi(int(floor(high.x / TILE)) + 1, 0, tile_cols - 1)
	var first_row := clampi(int(floor(low.y / TILE)) - 1, 0, tile_rows - 1)
	var last_row := clampi(int(floor(high.y / TILE)) + 1, 0, tile_rows - 1)
	var tiles := []
	for row in range(first_row, last_row + 1):
		for col in range(first_col, last_col + 1):
			tiles.append(row * tile_cols + col)
	return tiles


func _rebuild_mesh() -> void:
	tile_meshes = []
	for tile in tile_cols * tile_rows:
		var vertices := PackedVector2Array()
		var colours := PackedColorArray()
		for index in fill_tile_members[tile]:
			var colour := palette[fill_owner[index]] if fill_owner[index] < palette.size() else Color.MAGENTA
			if index + 1 == selected:
				colour = colour.lerp(Color.WHITE, LIGHTEN)
			for corner in fill_points[index]:
				vertices.append(corner)
				colours.append(colour)
		if vertices.is_empty():
			tile_meshes.append(null)
			continue
		var arrays := []
		arrays.resize(Mesh.ARRAY_MAX)
		arrays[Mesh.ARRAY_VERTEX] = vertices
		arrays[Mesh.ARRAY_COLOR] = colours
		var mesh := ArrayMesh.new()
		mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
		tile_meshes.append(mesh)
	queue_redraw()


func _draw() -> void:
	if tile_cols == 0:
		return
	var on_screen := _tiles_on_screen()
	# Below 3x zoom the pre-drawn picture stands in for the land fills; the tapped province is drawn over it.
	var overview := detail < PROVINCE_LABEL_DETAIL and overview_picture != null
	if overview:
		draw_texture_rect(overview_picture, Rect2(Vector2.ZERO, overview_size), false)
		if selected_mesh != null:
			draw_mesh(selected_mesh, null)
	else:
		for tile in on_screen:
			if tile_meshes[tile] != null:
				draw_mesh(tile_meshes[tile], null)
	if relief != null:
		var fade := clampf((detail - 1.0) / 2.0, 0.0, 1.0)
		if fade > 0.0:
			draw_texture_rect(relief, Rect2(Vector2.ZERO, relief_size), false, Color(1, 1, 1, fade))
	# Below 3x zoom the picture already has the borders and coasts; above it the vector lines draw them.
	for kind in EDGE_STYLE:
		# Fine province lines wait until the player zooms in (3x, like the province names).
		if kind == "0" and detail < PROVINCE_LABEL_DETAIL:
			continue
		if overview and kind != "0":
			continue
		var style: Array = EDGE_STYLE[kind]
		var buckets: Array = edge_tiles.get(kind, [])
		for tile in on_screen:
			var points: PackedVector2Array = buckets[tile]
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
