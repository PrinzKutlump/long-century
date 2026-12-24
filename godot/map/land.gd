extends Node2D

# Vector land for the map (GD4, B613). One clean tiling from bake_partition.py: every shape, the empty
# land and the lakes, with each border stored once. The meshes are built once; colours and borders follow
# a small owner table on the graphics chip (fill.gdshader, line.gdshader), so owner changes, selection and
# zoom rebuild nothing. The map is cut into square tiles and only tiles near the screen are drawn.

signal settled  # the zoom has stopped changing

const TILE := 512.0  # map pixels per tile side
const REACH := 64.0  # map px a tiled piece may stick out of its tile; larger pieces are always drawn
const NAMES = preload("res://map/names.gd")
const LOOK = preload("res://map/look.gd")
const SEA_SHADER = preload("res://map/sea.gdshader")
const FILL_SHADER = preload("res://map/fill.gdshader")
const LINE_SHADER = preload("res://map/line.gdshader")
const PROVINCE_NAME_DETAIL := 11.0  # as in the old game, province names wait for a closer view
const LINES := 1  # the line layer, as line.gdshader numbers it
const NAME_MARGIN := 240.0  # screen px of names drawn beyond each edge, ready for a pan

var fill_owner := PackedInt32Array()  # per province: owner index; write it, then call apply_owners()
var fill_points: Array = []   # per province: PackedVector2Array of triangle corners
var fill_meshes: Array = []   # per tile: ArrayMesh, or null
var line_meshes: Array = []   # per tile: ArrayMesh, or null
var tile_cols := 0
var tile_rows := 0
var palette: Array[Color] = []
var selected := 0
var line_scale := 1.0
var labels: Array = []
var terrain: Array[Texture2D] = []  # ground, sea, shade; empty without them
var map_size := Vector2.ZERO
var labels_on := true  # off while zooming; names come back once the zoom settles
var label_generation := 0
var _names: Array = []
var _names_key := ""
var _avoid_hash := 0  # the counters the cached names made room for
var keep_clear := Callable()  # screen boxes of the army counters, which names give way to
var player := ""
var on_own_land := Callable()  # asked whether a nation name at a map point is on that nation's land
var detail := 1.0  # zoom relative to the fit-to-screen zoom
var _owner_image: Image
var _owner_texture: ImageTexture
var _layers: Array[Node2D] = []
var _materials := {}  # layer -> ShaderMaterial
var _fill_material := ShaderMaterial.new()
var _sea_material := ShaderMaterial.new()
var _names_layer := Node2D.new()
var _drawn_tiles: Array = []  # what the layers last drew, so a short pan redraws nothing
var _drawn_at := Vector2.ZERO


# A ring that Geometry2D cannot triangulate gets a tiny outward offset so it closes again (PLAY5a).
static func triangles_for(outline: PackedVector2Array) -> PackedVector2Array:
	var corners := PackedVector2Array()
	var triangle_indices := Geometry2D.triangulate_polygon(outline)
	if not triangle_indices.is_empty():
		for corner in triangle_indices:
			corners.append(outline[corner])
		return corners
	for grow in [0.02, -0.02, 0.1, -0.1]:
		for piece in Geometry2D.offset_polygon(outline, grow):
			if Geometry2D.is_polygon_clockwise(piece):
				continue
			var repaired := Geometry2D.triangulate_polygon(piece)
			for corner in repaired:
				corners.append(piece[corner])
		if not corners.is_empty():
			break
	return corners


static func _outline(ring: Array) -> PackedVector2Array:
	var outline := PackedVector2Array()
	for index in range(0, ring.size(), 2):
		outline.append(Vector2(ring[index], ring[index + 1]))
	return outline


# The data's palette is sea, the nations in tag order, then unowned; `tags` names the same slots.
func load_data(data: Dictionary, tags: Array = []) -> void:
	palette = []
	for index in data.palette.size():
		var tag := str(tags[index]) if index < tags.size() else ""
		var colour := Color.html(data.palette[index])
		if index == 0:
			colour = LOOK.SEA
		elif index == data.palette.size() - 1:
			colour = LOOK.EMPTY
		else:
			colour = LOOK.nation(tag, colour)
		palette.append(colour)
	var count: int = data.fills.size()
	var empty_id := count + 1
	# Outlines in drawing order: an outline inside another is smaller, so large ones go first.
	var drawn: Array = []  # [area, id, triangle corners]
	var extent := Vector2.ZERO
	fill_owner.clear()
	fill_points.clear()
	for index in count:
		var fill: Dictionary = data.fills[index]
		var all := PackedVector2Array()
		for ring in fill.rings:
			var outline := _outline(ring)
			var corners := triangles_for(outline)
			all.append_array(corners)
			drawn.append([_area(outline), index + 1, corners])
		fill_owner.append(int(fill.o))
		fill_points.append(all)
	for group in [["empty", empty_id], ["water", 0]]:
		for ring in data.get(group[0], []):
			var outline := _outline(ring)
			drawn.append([_area(outline), group[1], triangles_for(outline)])
	drawn.sort_custom(func(a, b): return a[0] > b[0])
	for piece in drawn:
		for corner in piece[2]:
			extent = extent.max(corner)
	tile_cols = int(ceil(extent.x / TILE)) + 1
	tile_rows = int(ceil(extent.y / TILE)) + 1
	var size: Array = data.get("size", [0, 0])
	map_size = Vector2(size[0], size[1])
	_load_terrain()
	_build_fills(drawn)
	_build_lines(data.get("edges", []), empty_id)
	_owner_image = Image.create(empty_id + 1, 1, false, Image.FORMAT_R8)
	_owner_image.set_pixel(empty_id, 0, Color(float(palette.size() - 1) / 255.0, 0, 0))
	_owner_texture = ImageTexture.create_from_image(_owner_image)
	var palette_image := Image.create(palette.size(), 1, false, Image.FORMAT_RGBA8)
	for index in palette.size():
		palette_image.set_pixel(index, 0, palette[index])
	_build_layers(ImageTexture.create_from_image(palette_image))
	labels = data.get("labels", [])
	apply_owners()


func _load_terrain() -> void:
	terrain.clear()
	if map_size == Vector2.ZERO:
		return
	for name in ["ground", "sea", "shade"]:
		var path := "res://map/generated/%s.png" % name
		if not ResourceLoader.exists(path):
			terrain.clear()
			return
		terrain.append(load(path))


static func _area(outline: PackedVector2Array) -> float:
	var total := 0.0
	for index in outline.size():
		total += outline[index - 1].cross(outline[index])
	return absf(total) * 0.5


func _build_fills(drawn: Array) -> void:
	var vertices: Array = []
	var ids: Array = []
	for _tile in tile_cols * tile_rows + 1:  # the last one holds the large pieces
		vertices.append([])
		ids.append([])
	for piece in drawn:
		var corners: PackedVector2Array = piece[2]
		for at in range(0, corners.size(), 3):
			var middle := (corners[at] + corners[at + 1] + corners[at + 2]) / 3.0
			var large := maxf(maxf(middle.distance_to(corners[at]), middle.distance_to(corners[at + 1])),
				middle.distance_to(corners[at + 2])) > REACH
			var tile := tile_cols * tile_rows if large else _tile_of(middle)
			for step in 3:
				vertices[tile].append(corners[at + step])
				ids[tile].append(Vector2(piece[1], 0))
	fill_meshes = []
	for tile in tile_cols * tile_rows + 1:
		if vertices[tile].is_empty():
			fill_meshes.append(null)
			continue
		var arrays := []
		arrays.resize(Mesh.ARRAY_MAX)
		arrays[Mesh.ARRAY_VERTEX] = PackedVector2Array(vertices[tile])
		arrays[Mesh.ARRAY_TEX_UV] = PackedVector2Array(ids[tile])
		var mesh := ArrayMesh.new()
		mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
		fill_meshes.append(mesh)


func _build_lines(edges: Array, _empty_id: int) -> void:
	var all: Array = []
	for _tile in tile_cols * tile_rows + 1:
		all.append([[], [], []])  # vertices, uvs, colours
	for edge in edges:
		var a := int(edge[0])
		var b := int(edge[1])
		var flat: Array = edge[2]
		var packed := float(a * 1024 + b)
		for index in range(0, flat.size() - 2, 2):
			var start := Vector2(flat[index], flat[index + 1])
			var end := Vector2(flat[index + 2], flat[index + 3])
			if start == end:
				continue
			var along := (end - start).normalized()
			var direction := Color(along.x * 0.5 + 0.5, along.y * 0.5 + 0.5, 0.0, 1.0)
			var tile := tile_cols * tile_rows if start.distance_to(end) > REACH * 2.0 else _tile_of((start + end) * 0.5)
			for corner in 4:
				all[tile][0].append(end if corner == 1 or corner == 3 else start)
				all[tile][1].append(Vector2(packed, corner))
				all[tile][2].append(direction)
	line_meshes = _meshes(all)


func _meshes(tiles: Array) -> Array:
	var meshes := []
	for tile in tiles:
		if tile[0].is_empty():
			meshes.append(null)
			continue
		var arrays := []
		arrays.resize(Mesh.ARRAY_MAX)
		arrays[Mesh.ARRAY_VERTEX] = PackedVector2Array(tile[0])
		arrays[Mesh.ARRAY_TEX_UV] = PackedVector2Array(tile[1])
		arrays[Mesh.ARRAY_COLOR] = PackedColorArray(tile[2])
		var index := PackedInt32Array()
		for quad in range(0, tile[0].size(), 4):
			for corner in [0, 1, 3, 0, 3, 2]:
				index.append(quad + corner)
		arrays[Mesh.ARRAY_INDEX] = index
		var mesh := ArrayMesh.new()
		mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
		# Corners are moved sideways in the shader, so give the culling a margin.
		mesh.custom_aabb = mesh.get_aabb().grow(64.0)
		meshes.append(mesh)
	return meshes


func _layer(material: ShaderMaterial, draw: Callable) -> Node2D:
	var node := Node2D.new()
	node.material = material
	node.draw.connect(draw.bind(node))
	add_child(node)
	_layers.append(node)
	return node


func _line_material(layer: int, colour: Color) -> ShaderMaterial:
	var material := ShaderMaterial.new()
	material.shader = LINE_SHADER
	material.set_shader_parameter("layer", layer)
	material.set_shader_parameter("colour", colour)
	material.set_shader_parameter("coast_colour", LOOK.COAST_LINE)
	material.set_shader_parameter("province_colour", LOOK.PROVINCE_LINE)
	material.set_shader_parameter("player_colour", LOOK.PLAYER_LINE)
	material.set_shader_parameter("owner_map", _owner_texture)
	_materials[layer] = material
	return material


# Bottom to top: the sea, land, all borders and coasts in one pass, names.
func _build_layers(palette_texture: ImageTexture) -> void:
	for node in _layers:
		node.queue_free()
	_layers.clear()
	_sea_material.shader = SEA_SHADER
	if not terrain.is_empty():
		for material: ShaderMaterial in [_sea_material, _fill_material]:
			material.set_shader_parameter("sea_map", terrain[1])
			material.set_shader_parameter("deep", LOOK.SEA)
			material.set_shader_parameter("shallow", LOOK.SEA_SHALLOW)
			material.set_shader_parameter("foam", LOOK.SEA_FOAM)
	_layer(_sea_material, _draw_sea)
	_fill_material.shader = FILL_SHADER
	_fill_material.set_shader_parameter("owner_map", _owner_texture)
	_fill_material.set_shader_parameter("palette_map", palette_texture)
	_fill_material.set_shader_parameter("lighten", LOOK.SELECTED_LIGHTEN)
	_fill_material.set_shader_parameter("selected", selected)
	_fill_material.set_shader_parameter("terrain", 0.0 if terrain.is_empty() else 1.0)
	if not terrain.is_empty():
		_fill_material.set_shader_parameter("ground_map", terrain[0])
		_fill_material.set_shader_parameter("shade_map", terrain[2])
		_fill_material.set_shader_parameter("map_size", map_size)
		_fill_material.set_shader_parameter("ground_share", LOOK.GROUND_SHARE)
	_layer(_fill_material, _draw_fills)
	_layer(_line_material(LINES, LOOK.NATION_LINE), _draw_meshes)
	_names_layer = _layer(null, _draw_labels)


func _redraw() -> void:
	for node in _layers:
		node.queue_redraw()


func set_selected(province: int) -> void:
	selected = province
	_fill_material.set_shader_parameter("selected", province)


# `slot` is the player's owner index, which gets the gold outline.
func set_player(tag: String, slot := -1) -> void:
	if _materials.has(LINES):
		_materials[LINES].set_shader_parameter("player", slot)
	# Placing names is costly up close, so keep them unless the player or a counter has moved.
	var spots: int = hash(keep_clear.call()) if keep_clear.is_valid() else 0
	if tag == player and spots == _avoid_hash:
		return
	player = tag
	_avoid_hash = spots
	_names_key = ""
	_names_layer.queue_redraw()


# A province changed owner at play time: its colour and borders follow at once.
func change_owner(province: int, owner: int) -> void:
	if province < 1 or province > fill_owner.size():
		return
	fill_owner[province - 1] = owner
	apply_owners()


# Sends fill_owner to the owner table after it was written.
func apply_owners() -> void:
	if _owner_image == null:
		return
	for index in fill_owner.size():
		_owner_image.set_pixel(index + 1, 0, Color(float(fill_owner[index]) / 255.0, 0, 0))
	_owner_texture.update(_owner_image)
	_names_key = ""
	_names_layer.queue_redraw()


# Called when the zoom changes: lines and labels keep their size on screen.
func set_zoom(zoom: float, fit: float = 1.0) -> void:
	line_scale = 1.0 / maxf(zoom, 0.0001)
	detail = zoom / maxf(fit, 0.0001)
	var real := maxf(get_viewport().get_screen_transform().get_scale().x, 0.01) if is_inside_tree() else 1.0
	var thin := clampf(detail / LOOK.FULL_WIDTH_FROM, LOOK.THINNEST, 1.0)
	var province := LOOK.PROVINCE_WIDTH if detail >= LOOK.PROVINCE_LINES_FROM else 0.0
	for layer: int in _materials:
		var material: ShaderMaterial = _materials[layer]
		material.set_shader_parameter("width", LOOK.NATION_WIDTH * thin)
		material.set_shader_parameter("coast_width", LOOK.COAST_WIDTH * thin)
		material.set_shader_parameter("province_width", province * thin)
		material.set_shader_parameter("player_width", LOOK.PLAYER_WIDTH * thin)
		material.set_shader_parameter("unit", line_scale)
		material.set_shader_parameter("pixel", 1.0 / real)
	# Text is the costly part of a redraw, so hide it during a pinch and show it 0.15 s after.
	labels_on = false
	label_generation += 1
	var generation := label_generation
	get_tree().create_timer(0.15).timeout.connect(func() -> void:
		if generation == label_generation:
			labels_on = true
			settled.emit()
			_names_layer.queue_redraw())
	_redraw()


# The map moved: redraw only when other tiles or names may have come on screen.
func moved() -> void:
	var at := get_global_transform_with_canvas().origin
	if at.distance_to(_drawn_at) < NAME_MARGIN * 0.8 and _tiles_on_screen() == _drawn_tiles:
		return
	_redraw()


func _tile_of(point: Vector2) -> int:
	var col := clampi(int(point.x / TILE), 0, tile_cols - 1)
	var row := clampi(int(point.y / TILE), 0, tile_rows - 1)
	return row * tile_cols + col


# Tiles under the screen, with a margin for pieces that start just off screen, and the large pieces.
func _tiles_on_screen() -> Array:
	if tile_cols == 0:
		return []
	var inverse := get_global_transform_with_canvas().affine_inverse()
	var view := get_viewport_rect()
	var low: Vector2 = inverse * view.position
	var high: Vector2 = inverse * view.end
	var first := _tile_of(low - Vector2.ONE * REACH)
	var last := _tile_of(high + Vector2.ONE * REACH)
	var tiles := [tile_cols * tile_rows]
	for row in range(first / tile_cols, last / tile_cols + 1):
		for col in range(first % tile_cols, last % tile_cols + 1):
			tiles.append(row * tile_cols + col)
	return tiles


func _draw_fills(node: Node2D) -> void:
	_drawn_tiles = _tiles_on_screen()
	for tile in _drawn_tiles:
		if fill_meshes[tile] != null:
			node.draw_mesh(fill_meshes[tile], null)


func _draw_meshes(node: Node2D) -> void:
	var meshes := line_meshes
	for tile in _tiles_on_screen():
		if meshes[tile] != null:
			node.draw_mesh(meshes[tile], null)


func _draw_sea(node: Node2D) -> void:
	if not terrain.is_empty():
		node.draw_texture_rect(terrain[1], Rect2(Vector2.ZERO, map_size), false)


# The names now on the map, in screen pixels from the map origin; the army badges keep clear of them.
func placed_names() -> Array:
	var zoom := 1.0 / line_scale
	var kind := 0 if detail >= PROVINCE_NAME_DETAIL else 1
	var key := "%d %.4f %d" % [kind, zoom, labels.size()]
	if key != _names_key:
		_names_key = key
		var avoid: Array[Rect2] = []
		if keep_clear.is_valid():
			avoid.assign(keep_clear.call())
		_names = NAMES.place(labels, kind, zoom, on_own_land, avoid, player)
	return _names


func _draw_labels(node: Node2D) -> void:
	if not labels_on:
		return
	# Drawn in screen (canvas) space at their real pixel size, so they stay crisp (owner, 23 Dec 2026).
	var to_canvas := node.get_global_transform_with_canvas()
	node.draw_set_transform_matrix(to_canvas.affine_inverse())
	_drawn_at = to_canvas.origin
	var screen := get_viewport_rect().grow(NAME_MARGIN)
	for name: Dictionary in placed_names():
		var rect: Rect2 = name.rect
		rect.position += to_canvas.origin
		if not screen.intersects(rect):
			continue
		var font: Font = NAMES.nation_font() if name.nation else NAMES.PROVINCE_FONT
		var size: int = name.size
		var lines: PackedStringArray = name.lines
		var top := rect.position.y
		if name.flag != null:
			var box: Vector2 = name.flag_size
			var flag := Rect2(Vector2(rect.get_center().x - box.x * 0.5, top).round(), box)
			node.draw_rect(flag.grow(1.0), LOOK.NAME_FLAG_EDGE)
			node.draw_texture_rect(name.flag, flag, false)
			top += box.y + LOOK.NAME_FLAG_GAP
		for row in lines.size():
			var width := font.get_string_size(lines[row], HORIZONTAL_ALIGNMENT_LEFT, -1, size).x
			var baseline := Vector2(rect.get_center().x - width * 0.5, top + (row + 0.8) * size * NAMES.LINE_HEIGHT)
			node.draw_string_outline(font, baseline, lines[row], HORIZONTAL_ALIGNMENT_LEFT, -1, size, LOOK.NAME_HALO_SIZE,
				LOOK.NAME_HALO)
			node.draw_string(font, baseline, lines[row], HORIZONTAL_ALIGNMENT_LEFT, -1, size,
				LOOK.NAME if name.nation else LOOK.PROVINCE_NAME)
