extends Node2D

signal province_selected(id: int)

const Picker = preload("res://map/picker.gd")
const LAND = preload("res://map/land.gd")
const BACKDROP = preload("res://map/backdrop.gd")
const TINT_LAYER = preload("res://map/tint_layer.gd")
const BUILDINGS = preload("res://map/buildings.gd")
const UNITS = preload("res://map/units.gd")
const OVERVIEW_SHADER = preload("res://map/overview.gdshader")
const MAP_DIR = "res://map/generated/"
const TAP_SLOP = 12.0
const MAX_ZOOM = 24.0  # GD4: doubled after the 3,000-province stress test (needs about 24x)
const OVERVIEW_DETAIL := 3.0  # below this zoom (x fit) the coloured overview stands in for vector land

var picker := Picker.new()
var province_index: Array
var static_map_bytes := 0
var _owner_by_tag := {}
var _unowned := 0
var _shapes_by_sim := {}
var _owners_ready := false
var _batch_owners := false
var _batch_fill := PackedInt32Array()
var _overview_dirty := false

var map_rect := ColorRect.new()
var land := LAND.new()
var buildings := BUILDINGS.new()
var units := UNITS.new()
var backdrop := BACKDROP.new()
var _pending_campaign_view: Dictionary
# Overview (below 3x zoom): ID picture coloured on screen from the owner table (overview.gdshader).
var overview := ColorRect.new()
var overview_material: ShaderMaterial
var overview_owner_image: Image
var overview_owner_texture: ImageTexture
var overview_ready := false
var tint := TINT_LAYER.new()
var tint_ready := false
var touches := {}
var press_origin := Vector2.ZERO
var moved := false
var mouse_down := false
var zoom := 1.0
var fit_scale := 1.0
var last_screen := Vector2.ZERO
# Test-build readout for the A56 phone test (GD5): selected province and frame rate.
const SHOW_READOUT := false
var readout := Label.new()
var selected_tag := ""
var worst_frame_ms := 0.0
var readout_clock := 0.0


func _ready() -> void:
	var texture := load(MAP_DIR + "province_ids.png") as Texture2D
	var metadata = JSON.parse_string(FileAccess.get_file_as_string(MAP_DIR + "province_index.json"))
	if texture == null or not metadata is Dictionary:
		push_error("Bake the province map with godot/map/bake_shapes.py before importing the project.")
		return

	var image := texture.get_image()
	picker.decode(image)
	province_index = metadata.provinces
	_index_shapes(metadata)
	var vector = JSON.parse_string(FileAccess.get_file_as_string(MAP_DIR + "vector.json"))
	if not vector is Dictionary:
		push_error("Bake the vector map with godot/map/bake_shapes.py before importing the project.")
		return

	map_rect.color = Color.html(vector.palette[0])
	map_rect.size = Vector2(picker.size)
	map_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	# The sea is the clear colour, so it also fills the screen beside the map; drawing it again costs a frame.
	RenderingServer.set_default_clear_color(map_rect.color)
	map_rect.self_modulate.a = 0.0
	add_child(map_rect)
	# Neutral ground for land with no province goes under everything else.
	map_rect.add_child(backdrop)
	var mask := load(MAP_DIR + "land_mask.png") as Texture2D
	if mask != null:
		backdrop.load_land(mask, Vector2(picker.size), Color.html(vector.palette[-1]))
	backdrop.load_gaps(vector.get("gaps", []), vector.fills, vector.palette)
	# The overview goes in next, so the vector land and its lines draw over it.
	_build_overview(vector.palette)
	map_rect.add_child(land)
	land.load_data(vector)
	_apply_owners(_pending_campaign_view)
	buildings.setup(province_index)
	map_rect.add_child(buildings)
	buildings.set_campaign_view(_pending_campaign_view)
	units.setup(picker, province_index, metadata.palette)
	land.keep_clear = func() -> Array: return units.spots().map(func(spot): return spot.rect)
	var slots := {}
	for record: Dictionary in province_index:
		slots[record.owner_tag] = int(record.owner)
	land.on_own_land = func(label: Dictionary, point: Vector2) -> bool:
		var id: int = picker.province_at(Vector2i(point))
		return id > 0 and int(province_index[id - 1].owner) == slots.get(str(label.get("g", "")), -1)
	buildings.land = land
	land.settled.connect(buildings.settle)
	map_rect.add_child(units)
	units.set_campaign_view(_pending_campaign_view)
	land.set_player(str(_pending_campaign_view.get("country", "")))
	_pending_campaign_view = {}
	# Colonization tint (GD33): inhospitable land takes its neighbour's owner colour.
	var tint_table = JSON.parse_string(FileAccess.get_file_as_string(MAP_DIR + "tint.json"))
	if tint_table is Dictionary:
		var tags: Array = province_index.map(func(record): return record.tag)
		tint.load_table(tint_table, tags)
		tint_ready = true
		_retint()
	else:
		push_warning("Run godot/map/bake_tint.py after bake_shapes.py to tint inhospitable land.")
	static_map_bytes = picker.ids.size() + picker.size.x * picker.size.y * 4 + 65536 + 1024
	static_map_bytes += backdrop.vertex_count * 8 + picker.size.x * picker.size.y / 4  # half-size land mask
	if land.relief != null:
		static_map_bytes += land.relief.get_width() * land.relief.get_height() * 4
	if overview_ready:
		static_map_bytes += 2048 * 1334 * 3  # overview ID picture, RGB at half width
	get_viewport().size_changed.connect(_on_resize)
	_fit()
	# Owner (23 Dec 2026): the fps / worst-ms readout is hidden by default, even in test builds.
	# It appears only when SHOW_READOUT is set; a Settings switch for it is a later ticket.
	if OS.is_debug_build() and SHOW_READOUT:
		var layer := CanvasLayer.new()
		readout.position = Vector2(12, 8)
		readout.add_theme_font_size_override("font_size", 18)
		layer.add_child(readout)
		add_child(layer)
	set_process(readout.is_inside_tree())


func set_campaign_view(view: Dictionary) -> void:
	_apply_owners(view)
	if units.is_inside_tree():
		buildings.set_campaign_view(view)
		units.set_campaign_view(view)
		land.set_player(str(view.get("country", "")))
	else:
		_pending_campaign_view = view


func _index_shapes(metadata: Dictionary) -> void:
	var raw_tags: Variant = metadata.get("owner_tags", [])
	var tags: Array = raw_tags if raw_tags is Array else []
	_owner_by_tag = {}
	for index in tags.size():
		_owner_by_tag[str(tags[index])] = index
	var palette: Array = metadata.get("palette", [])
	_unowned = maxi(0, tags.size() - 1 if not tags.is_empty() else palette.size() - 1)
	_shapes_by_sim = {}
	for index in province_index.size():
		var sim := str(province_index[index].sim)
		if sim == "":
			continue
		if not _shapes_by_sim.has(sim):
			_shapes_by_sim[sim] = []
		_shapes_by_sim[sim].append(index)
	_owners_ready = true


func _apply_owners(view: Dictionary) -> void:
	if not _owners_ready:
		return
	var entries: Variant = view.get("provinces")
	if not entries is Array or entries.is_empty():
		return
	_batch_owners = true
	_batch_fill = land.fill_owner
	_overview_dirty = false
	var changed := false
	for entry in entries:
		if not entry is Dictionary:
			continue
		var id := str(entry.get("id", ""))
		if not _shapes_by_sim.has(id):
			continue
		var owner := _unowned
		var tag: Variant = entry.get("owner")
		if tag is String and _owner_by_tag.has(tag):
			owner = int(_owner_by_tag[tag])
		for index in _shapes_by_sim[id]:
			if int(province_index[index].owner) != owner:
				change_owner(index + 1, owner)
				changed = true
	_batch_owners = false
	if changed:
		_flush_owners()


func _flush_owners() -> void:
	var owners: PackedInt32Array = _batch_fill
	if tint_ready:
		_apply_tint(owners)
	_flush_overview()
	land.fill_owner = owners
	backdrop.sync_owners(owners)
	land._rebuild_mesh()


# Builds the coloured overview: the half-width ID picture plus two small tables the shader reads.
# The owner table holds one owner index per province (changed live by change_owner); the palette
# holds one colour per owner index.
func _build_overview(palette: Array) -> void:
	if not ResourceLoader.exists(MAP_DIR + "overview_ids.png"):
		return
	var count := province_index.size()
	overview_owner_image = Image.create(count + 1, 1, false, Image.FORMAT_R8)
	for index in count:
		overview_owner_image.set_pixel(index + 1, 0, Color(float(province_index[index].owner) / 255.0, 0, 0))
	overview_owner_texture = ImageTexture.create_from_image(overview_owner_image)
	var palette_image := Image.create(palette.size(), 1, false, Image.FORMAT_RGBA8)
	for index in palette.size():
		palette_image.set_pixel(index, 0, Color.html(palette[index]))
	overview_material = ShaderMaterial.new()
	overview_material.shader = OVERVIEW_SHADER
	overview_material.set_shader_parameter("id_map", load(MAP_DIR + "overview_ids.png") as Texture2D)
	overview_material.set_shader_parameter("owner_map", overview_owner_texture)
	overview_material.set_shader_parameter("palette_map", ImageTexture.create_from_image(palette_image))
	overview_material.set_shader_parameter("province_count", float(count))
	overview_material.set_shader_parameter("owner_count", float(palette.size()))
	overview_material.set_shader_parameter("selected", 0.0)
	overview_material.set_shader_parameter("land_mask", load(MAP_DIR + "land_mask.png") as Texture2D)
	overview_material.set_shader_parameter("land_colour", Color.html(palette[-1]))
	overview.material = overview_material
	overview.size = Vector2(picker.size)
	overview.mouse_filter = Control.MOUSE_FILTER_IGNORE
	map_rect.add_child(overview)
	overview_ready = true


# Ownership changes at play time (annexation, war, colonization). Only one table entry changes.
func change_owner(province: int, owner: int) -> void:
	if province < 1 or province > province_index.size():
		return
	province_index[province - 1].owner = owner
	if _batch_owners:
		_write_owner_pixel(province, owner)
		_batch_fill[province - 1] = owner
		return
	_paint(province, owner)
	_retint()


# Paints one province in the vector land and the overview. Tinted shapes go through here only:
# they are not sim provinces, so province_index keeps their own (unowned) record.
func _paint(province: int, owner: int) -> void:
	_write_owner_pixel(province, owner)
	_flush_overview()
	land.change_owner(province, owner)
	backdrop.change_owner(province, owner)


func _write_owner_pixel(province: int, owner: int) -> void:
	if not overview_ready:
		return
	overview_owner_image.set_pixel(province, 0, Color(float(owner) / 255.0, 0, 0))
	_overview_dirty = true


func _flush_overview() -> void:
	if overview_ready and _overview_dirty:
		overview_owner_texture.update(overview_owner_image)
		_overview_dirty = false


# Writes the neighbour owner slots of inhospitable shapes into owners; returns true when any exist.
func _apply_tint(owners: PackedInt32Array) -> bool:
	var changes: Dictionary = tint.owners_for(owners)
	for index in changes:
		var owner := int(changes[index])
		owners[index] = owner
		_write_owner_pixel(index + 1, owner)
	return not changes.is_empty()


# Recomputes the colonization tint from the current owners and paints the inhospitable shapes.
func _retint() -> void:
	if not tint_ready:
		return
	var owners: PackedInt32Array = land.fill_owner
	if not _apply_tint(owners):
		return
	_flush_overview()
	land.fill_owner = owners
	backdrop.sync_owners(owners)
	land._rebuild_mesh()


func _show_zoom() -> void:
	map_rect.scale = Vector2.ONE * zoom
	land.set_zoom(zoom, fit_scale)
	units.set_zoom(zoom)
	buildings.set_zoom(zoom, fit_scale)
	if overview_ready:
		overview.visible = zoom < fit_scale * OVERVIEW_DETAIL
		backdrop.visible = not overview.visible  # the overview shader paints the empty land itself
		land.set_overview_active(overview.visible)


func _fit() -> void:
	var screen := get_viewport_rect().size
	fit_scale = minf(screen.x / picker.size.x, screen.y / picker.size.y)
	zoom = fit_scale
	_show_zoom()
	map_rect.position = (screen - map_rect.size * zoom) * 0.5
	last_screen = screen


# Android resizes the window when system bars or the keyboard show; keep the player's view.
func _on_resize() -> void:
	var screen := get_viewport_rect().size
	if map_rect.size.x <= 0 or screen.x <= 0:
		return
	var centre := (last_screen * 0.5 - map_rect.position) / zoom
	fit_scale = minf(screen.x / map_rect.size.x, screen.y / map_rect.size.y)
	zoom = clampf(zoom, fit_scale, fit_scale * MAX_ZOOM)
	_show_zoom()
	map_rect.position = screen * 0.5 - centre * zoom
	last_screen = screen
	_clamp_pan()


func _clamp_pan() -> void:
	var screen := get_viewport_rect().size
	var slack := screen - map_rect.size * zoom
	map_rect.position.x = slack.x * 0.5 if slack.x >= 0 else clampf(map_rect.position.x, slack.x, 0)
	map_rect.position.y = slack.y * 0.5 if slack.y >= 0 else clampf(map_rect.position.y, slack.y, 0)


func _zoom_at(point: Vector2, multiplier: float) -> void:
	var next := clampf(zoom * multiplier, fit_scale, fit_scale * MAX_ZOOM)
	map_rect.position = point - (point - map_rect.position) * (next / zoom)
	zoom = next
	_show_zoom()
	_clamp_pan()


func province_at_screen(point: Vector2) -> int:
	var pixel := ((point - map_rect.position) / zoom).floor()
	return picker.province_at(Vector2i(pixel))


## PLAY5c: the sim province (e.g. "PAR") under a map shape id, or "" for sea and unknown ids.
func sim_province_at(id: int) -> String:
	if id <= 0 or id > province_index.size():
		return ""
	return str(province_index[id - 1].sim)


func _select(point: Vector2) -> void:
	var id := province_at_screen(point)
	land.set_selected(id)
	if overview_ready:
		overview_material.set_shader_parameter("selected", float(id))
	selected_tag = province_index[id - 1].tag if id > 0 else ""
	province_selected.emit(id)


# Rebuild the readout text 4 times a second, not every frame; show the worst frame
# of that window so a stutter is visible even when the average is 120 fps.
func _process(delta: float) -> void:
	worst_frame_ms = maxf(worst_frame_ms, delta * 1000.0)
	readout_clock += delta
	if readout_clock < 0.25:
		return
	readout.text = "%d fps  worst %.0f ms  %s" % [Engine.get_frames_per_second(), worst_frame_ms, selected_tag]
	readout_clock = 0.0
	worst_frame_ms = 0.0


func _unhandled_input(event: InputEvent) -> void:
	if picker.size == Vector2i.ZERO:
		return
	if event is InputEventScreenTouch:
		if event.pressed:
			touches[event.index] = event.position
			moved = touches.size() > 1
			press_origin = event.position
		elif touches.has(event.index):
			touches.erase(event.index)
			if not moved and not event.canceled:
				_select(event.position)
	elif event is InputEventScreenDrag and touches.has(event.index):
		var previous: Vector2 = touches[event.index]
		touches[event.index] = event.position
		if touches.size() == 2:
			var other := _other_touch(event.index)
			var distance := previous.distance_to(other)
			map_rect.position += (event.position - previous) * 0.5
			if distance > 0:
				_zoom_at((event.position + other) * 0.5, event.position.distance_to(other) / distance)
		elif touches.size() == 1:
			_drag(event.position, event.position - previous)
	elif event is InputEventMouseButton and event.device != InputEvent.DEVICE_ID_EMULATION:
		if event.button_index == MOUSE_BUTTON_LEFT:
			mouse_down = event.pressed
			if mouse_down:
				press_origin = event.position
				moved = false
			elif not moved:
				_select(event.position)
		elif event.pressed and event.button_index == MOUSE_BUTTON_WHEEL_UP:
			_zoom_at(event.position, 1.15)
		elif event.pressed and event.button_index == MOUSE_BUTTON_WHEEL_DOWN:
			_zoom_at(event.position, 1.0 / 1.15)
	elif event is InputEventMouseMotion and mouse_down and event.device != InputEvent.DEVICE_ID_EMULATION:
		_drag(event.position, event.relative)


func _drag(point: Vector2, relative: Vector2) -> void:
	if moved or press_origin.distance_to(point) > TAP_SLOP:
		moved = true
		map_rect.position += relative
		_clamp_pan()


# The second finger's position, found without building arrays on every drag event.
func _other_touch(index: int) -> Vector2:
	for key in touches:
		if key != index:
			return touches[key]
	return touches[index]
