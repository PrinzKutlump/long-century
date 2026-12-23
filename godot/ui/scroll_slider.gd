extends HSlider
## #2118: a slider inside a scrolling sheet, behaving like the old web range input.
## A sideways drag (or a tap) sets the value; an up or down swipe scrolls the sheet
## and leaves the value alone. Godot's own slider would jump the value on touch.

const SLOP := 10.0

var _from := Vector2.ZERO
var _last_y := 0.0
var _mode := ""  # "", "press", "slide" or "scroll"

func _gui_input(event: InputEvent) -> void:

	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		accept_event()
		if event.pressed:
			_mode = "press"
			_from = event.global_position
			_last_y = event.global_position.y
			return
		if _mode == "press" and editable:
			_begin_slide()
			_set_from(event.position.x)
		if _mode == "slide":
			drag_ended.emit.call_deferred(true) # the sheet rebuilds on release
		_mode = ""
	elif event is InputEventMouseMotion and _mode != "":
		accept_event()
		var moved: Vector2 = event.global_position - _from
		if _mode == "press" and moved.length() > SLOP:
			if absf(moved.x) > absf(moved.y) and editable:
				_begin_slide()
			else:
				_mode = "scroll"
		if _mode == "slide":
			_set_from(event.position.x)
		elif _mode == "scroll":
			_scroll_by(event.global_position.y - _last_y)
			_last_y = event.global_position.y

func _begin_slide() -> void:
	_mode = "slide"
	drag_started.emit()

func _set_from(x: float) -> void:
	var thumb := get_theme_icon("grabber").get_width()
	value = lerpf(min_value, max_value, clampf((x - thumb * 0.5) / maxf(size.x - thumb, 1.0), 0.0, 1.0))

func _scroll_by(dy: float) -> void:
	var parent := get_parent()
	while parent != null and not parent is ScrollContainer:
		parent = parent.get_parent()
	if parent != null:
		(parent as ScrollContainer).scroll_vertical -= roundi(dy)
