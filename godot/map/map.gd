extends Node2D

signal province_selected(id: int)
## Round 7c: a finger held still on a province (the shell starts building there).
signal province_held(id: int)

const Picker = preload("res://map/picker.gd")
const LAND = preload("res://map/land.gd")
const TINT_LAYER = preload("res://map/tint_layer.gd")
const BUILDINGS = preload("res://map/buildings.gd")
const PRICE_TAGS = preload("res://map/price_tags.gd")
const HOLD_SECONDS := 0.5
const UNITS = preload("res://map/units.gd")
const STARS = preload("res://map/stars.gd")
const LOOK = preload("res://map/look.gd")
const MAP_DIR = "res://map/generated/"
const TAP_SLOP = 12.0
const MAX_ZOOM = 24.0  # GD4: doubled after the 3,000-province stress test (needs about 24x)
const DOUBLE_TAP_MS := 300
const DOUBLE_TAP_REACH := 40.0  # screen px between the two taps
const DOUBLE_TAP_ZOOM := 2.0
const OPENING_ZOOM := 6.5  # zoom (x whole world) a campaign opens at, over the player's land

var picker := Picker.new()
var province_index: Array
var static_map_bytes := 0
var border_edges: Array = []  # [shape, shape, points]: the war scene glows along these
var _owner_by_tag := {}
var _unowned := 0
var _shapes_by_sim := {}
var _owners_ready := false
var _batch_owners := false
var _batch_fill := PackedInt32Array()
var _tags: Array = []
var _capitals := {}
var _tap_at := Vector2.ZERO
var _tap_time := -DOUBLE_TAP_MS
var _press := 0  # counts presses, so a hold timer knows whether its press is still down
var _held := false
var _player_tag := ""
var _framed := false
var _inset_left := 0.0
var _inset_right := 0.0

var map_rect := ColorRect.new()
var land := LAND.new()
var buildings := BUILDINGS.new()
var units := UNITS.new()
var stars := STARS.new()
var price_tags := PRICE_TAGS.new()  # B620: build prices, shown by the Build page
var _pending_campaign_view: Dictionary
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

	map_rect.color = LOOK.SEA
	map_rect.size = Vector2(picker.size)
	map_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	# The sea is the clear colour, so it also fills the screen beside the map; drawing it again costs a frame.
	RenderingServer.set_default_clear_color(map_rect.color)
	map_rect.self_modulate.a = 0.0
	add_child(map_rect)
	map_rect.add_child(land)
	_tags = metadata.get("owner_tags", [])
	_capitals = metadata.get("capitals", {})
	land.load_data(vector, _tags)
	border_edges = vector.get("edges", [])
	_apply_owners(_pending_campaign_view)
	buildings.setup(province_index, _rail_links(vector.get("edges", [])))
	map_rect.add_child(buildings)
	buildings.set_campaign_view(_pending_campaign_view)
	units.setup(picker, province_index, metadata.palette, vector.get("empty", []))
	land.keep_clear = func() -> Array: return units.spots().map(func(spot): return spot.rect)
	var slots := {}
	for record: Dictionary in province_index:
		slots[record.owner_tag] = int(record.owner)
	land.on_own_land = func(label: Dictionary, point: Vector2) -> bool:
		var id: int = picker.province_at(Vector2i(point))
		return id > 0 and int(province_index[id - 1].owner) == slots.get(str(label.get("g", "")), -1)
	buildings.land = land
	buildings.picker = picker
	land.settled.connect(buildings.settle)
	stars.picker = picker
	stars.land = land
	stars.units = units
	stars.buildings = buildings
	stars.setup(_capitals, _owner_by_tag)
	land.settled.connect(stars.queue_redraw)
	map_rect.add_child(stars)
	map_rect.add_child(units)
	price_tags.map = self
	add_child(price_tags)  # in screen pixels, over everything on the map
	units.set_campaign_view(_pending_campaign_view)
	var opening := _pending_campaign_view
	_set_player(opening)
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
	static_map_bytes = picker.ids.size() + 65536 + 1024
	for meshes: Array in [land.fill_meshes, land.line_meshes]:
		for mesh: ArrayMesh in meshes:
			if mesh != null:  # position, uv and colour per corner
				static_map_bytes += mesh.surface_get_array_len(0) * (8 + 8 + 4)
	for picture: Texture2D in land.terrain:  # the data holds the smaller copies too; RGB is stored as four bytes
		var copy := picture.get_image()
		var bytes := copy.get_data().size()
		static_map_bytes += bytes * 4 / 3 if copy.get_format() == Image.FORMAT_RGB8 else bytes
	get_viewport().size_changed.connect(_on_resize)
	_fit()
	_frame_player(opening)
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
		stars.queue_redraw()
		_set_player(view)
		_frame_player(view)
	else:
		_pending_campaign_view = view


func _set_player(view: Dictionary) -> void:
	var tag := str(view.get("country", ""))
	if tag != "":
		_player_tag = tag
	land.set_player(_player_tag, int(_owner_by_tag.get(_player_tag, -1)))


# The first view of a campaign opens over the player's land, not the whole world.
func _frame_player(view: Dictionary) -> void:
	if _framed or not view.has("country") or not _owner_by_tag.has(str(view.country)):
		return
	var slot: int = _owner_by_tag[str(view.country)]
	var centres: Array[Vector2] = []
	for record: Dictionary in province_index:
		if int(record.owner) == slot:
			centres.append(Vector2(record.centre[0], record.centre[1]))
	if centres.is_empty():
		return
	_framed = true
	var xs := centres.map(func(point): return point.x)
	var ys := centres.map(func(point): return point.y)
	xs.sort()
	ys.sort()
	focus(Vector2(xs[xs.size() / 2], ys[ys.size() / 2]), fit_scale * OPENING_ZOOM)


## The shell calls this with true while the Economy page is open: houses and railways show only then.
func set_buildings_shown(shown: bool) -> void:
	buildings.set_shown(shown)
	stars.queue_redraw()


# Pairs of neighbouring sim provinces, from the borders the shapes share.
func _rail_links(edges: Array) -> Array:
	var links := {}
	for edge: Array in edges:
		var a := int(edge[0])
		var b := int(edge[1])
		if a < 1 or b < 1 or a > province_index.size() or b > province_index.size():
			continue
		var first: String = province_index[a - 1].sim
		var second: String = province_index[b - 1].sim
		if first != second:
			links[first + "/" + second if first < second else second + "/" + first] = [first, second]
	return links.values()


## The flag in the top-left box centres the player's capital, zooming in if the view is far out.
func focus_capital() -> void:
	if not _capitals.has(_player_tag):
		return
	var point: Array = _capitals[_player_tag]
	focus(Vector2(point[0], point[1]), maxf(zoom, fit_scale * OPENING_ZOOM))


func _start_hold(point: Vector2) -> void:
	_press += 1
	_held = false
	var press := _press
	get_tree().create_timer(HOLD_SECONDS).timeout.connect(_on_hold.bind(press, point))


# The press is still down, one finger, and has not dragged the map.
func _on_hold(press: int, point: Vector2) -> void:
	if press != _press or moved or touches.size() > 1 or price_tags.covers(point):
		return
	var id := province_at_screen(point)
	if id <= 0:
		return
	_held = true
	land.set_selected(id)
	selected_tag = province_index[id - 1].tag
	province_held.emit(id)


# One tap selects at once; a second one close by and soon after zooms in there instead.
func _tap(point: Vector2) -> void:
	if price_tags.take_tap(point):
		_tap_time = -DOUBLE_TAP_MS
		return
	var now := Time.get_ticks_msec()
	if now - _tap_time <= DOUBLE_TAP_MS and point.distance_to(_tap_at) <= DOUBLE_TAP_REACH:
		_tap_time = -DOUBLE_TAP_MS
		_zoom_at(point, DOUBLE_TAP_ZOOM)
		return
	_tap_at = point
	_tap_time = now
	_select(point)


## Centres a map point in the part of the screen the side panels leave open.
func focus(point: Vector2, scale_to: float = 0.0) -> void:
	if scale_to > 0.0:
		zoom = clampf(scale_to, fit_scale, fit_scale * MAX_ZOOM)
		_show_zoom()
	map_rect.position = _visible_centre() - point * zoom
	_clamp_pan()


## The new shell lets the map fill the screen under the rail and the side panel: tell the map how many
## screen pixels each side covers. The point at the centre of the open part stays there; 0, 0 restores.
func set_view_insets(left: float, right: float) -> void:
	var point := (_visible_centre() - map_rect.position) / zoom
	_inset_left = maxf(left, 0.0)
	_inset_right = maxf(right, 0.0)
	focus(point)


func _visible_centre() -> Vector2:
	var screen := get_viewport_rect().size
	return Vector2((_inset_left + screen.x - _inset_right) * 0.5, screen.y * 0.5)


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
	land.fill_owner = owners
	land.apply_owners()


# Ownership changes at play time (annexation, war, colonization). Only one table entry changes.
func change_owner(province: int, owner: int) -> void:
	if province < 1 or province > province_index.size():
		return
	province_index[province - 1].owner = owner
	if _batch_owners:
		_batch_fill[province - 1] = owner
		return
	land.change_owner(province, owner)
	_retint()


# Writes the neighbour owner slots of inhospitable shapes into owners; returns true when any exist.
func _apply_tint(owners: PackedInt32Array) -> bool:
	var changes: Dictionary = tint.owners_for(owners)
	for index in changes:
		var owner := int(changes[index])
		owners[index] = owner
	return not changes.is_empty()


# Recomputes the colonization tint from the current owners and paints the inhospitable shapes.
func _retint() -> void:
	if not tint_ready:
		return
	var owners: PackedInt32Array = land.fill_owner
	if not _apply_tint(owners):
		return
	land.fill_owner = owners
	land.apply_owners()


func _show_zoom() -> void:
	map_rect.scale = Vector2.ONE * zoom
	land.set_zoom(zoom, fit_scale)
	units.set_zoom(zoom, fit_scale)
	buildings.set_zoom(zoom, fit_scale)
	stars.set_zoom(zoom, fit_scale)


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
	# A covered strip can be panned into view, so the map may move that far past its own edge.
	if slack.x >= 0:
		map_rect.position.x = slack.x * 0.5 + (_inset_left - _inset_right) * 0.5
	else:
		map_rect.position.x = clampf(map_rect.position.x, slack.x - _inset_right, _inset_left)
	map_rect.position.y = slack.y * 0.5 if slack.y >= 0 else clampf(map_rect.position.y, slack.y, 0)
	land.moved()


func _zoom_at(point: Vector2, multiplier: float) -> void:
	var next := clampf(zoom * multiplier, fit_scale, fit_scale * MAX_ZOOM)
	map_rect.position = point - (point - map_rect.position) * (next / zoom)
	zoom = next
	_show_zoom()
	_clamp_pan()


func province_at_screen(point: Vector2) -> int:
	var pixel := ((point - map_rect.position) / zoom).floor()
	return picker.province_at(Vector2i(pixel))


## The map pixel a price tag or marker of a sim province stands on; Vector2.INF if it has no shape.
func sim_centre(sim: String) -> Vector2:
	var shapes: Array = _shapes_by_sim.get(sim, [])
	if shapes.is_empty():
		return Vector2.INF
	var best: int = shapes[0]
	for index: int in shapes:
		if province_index[index].tag == sim:
			best = index
	return Vector2(province_index[best].centre[0], province_index[best].centre[1])


## PLAY5c: the sim province (e.g. "PAR") under a map shape id, or "" for sea and unknown ids.
func sim_province_at(id: int) -> String:
	if id <= 0 or id > province_index.size():
		return ""
	return str(province_index[id - 1].sim)


func _select(point: Vector2) -> void:
	var id := province_at_screen(point)
	land.set_selected(id)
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
			_start_hold(event.position)
		elif touches.has(event.index):
			touches.erase(event.index)
			_press += 1
			if not moved and not _held and not event.canceled:
				_tap(event.position)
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
				_start_hold(event.position)
			else:
				_press += 1
				if not moved and not _held:
					_tap(event.position)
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
