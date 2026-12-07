extends Node2D

signal province_selected(id: int)

const Picker = preload("res://map/picker.gd")
const LAND = preload("res://map/land.gd")
const MAP_DIR = "res://map/generated/"
const TAP_SLOP = 12.0
const MAX_ZOOM = 24.0  # GD4: doubled after the 3,000-province stress test (needs about 24x)

var picker := Picker.new()
var province_index: Array
var static_map_bytes := 0

var map_rect := ColorRect.new()
var land := LAND.new()
var touches := {}
var press_origin := Vector2.ZERO
var moved := false
var mouse_down := false
var zoom := 1.0
var fit_scale := 1.0
var last_screen := Vector2.ZERO
# Test-build readout for the A56 phone test (GD5): selected province and frame rate.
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
	var vector = JSON.parse_string(FileAccess.get_file_as_string(MAP_DIR + "vector.json"))
	if not vector is Dictionary:
		push_error("Bake the vector map with godot/map/bake_shapes.py before importing the project.")
		return

	map_rect.color = Color.html(vector.palette[0])
	map_rect.size = Vector2(picker.size)
	map_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(map_rect)
	map_rect.add_child(land)
	land.load_data(vector)
	# The relief overlay is optional; it is re-baked for this frame (see README).
	if ResourceLoader.exists(MAP_DIR + "relief.png"):
		land.set_relief(load(MAP_DIR + "relief.png") as Texture2D, Vector2(picker.size))
	# Pre-drawn overview (half width, fills and borders, from bake_shapes.py); vector land takes over at 3x.
	if ResourceLoader.exists(MAP_DIR + "overview.png"):
		var overview_picture := load(MAP_DIR + "overview.png") as Texture2D
		land.set_overview(overview_picture, Vector2(picker.size))
	static_map_bytes = picker.ids.size() + picker.size.x * picker.size.y * 4 + 65536 + 1024
	if land.relief != null:
		static_map_bytes += land.relief.get_width() * land.relief.get_height() * 4
	if land.overview_picture != null:
		static_map_bytes += land.overview_picture.get_width() * land.overview_picture.get_height() * 4
	get_viewport().size_changed.connect(_on_resize)
	_fit()
	if OS.is_debug_build():
		var layer := CanvasLayer.new()
		readout.position = Vector2(12, 8)
		readout.add_theme_font_size_override("font_size", 18)
		layer.add_child(readout)
		add_child(layer)
	set_process(readout.is_inside_tree())


func _show_zoom() -> void:
	map_rect.scale = Vector2.ONE * zoom
	land.set_zoom(zoom, fit_scale)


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
