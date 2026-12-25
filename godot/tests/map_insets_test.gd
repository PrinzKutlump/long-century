extends SceneTree

## The new shell covers the left and right of the screen (B613): the map centres in what is left,
## a campaign opens over the player's land, and covered edges can be dragged into view.

const MAP = preload("res://map/map.tscn")

var _failures := 0


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	create_timer(60.0).timeout.connect(func() -> void: quit(1))
	root.size = Vector2i(915, 412)
	var map = MAP.instantiate()
	root.add_child(map)
	await process_frame
	map.set_campaign_view({"country": "OTT"})
	_expect(map.zoom > map.fit_scale * 3.0, "the campaign did not open over the player's land")
	var centre: Vector2 = (Vector2(457.5, 206) - map.map_rect.position) / map.zoom
	map.set_view_insets(76.0, 400.0)
	var open_centre := Vector2((76.0 + 915.0 - 400.0) * 0.5, 206.0)
	_expect((map.map_rect.position + centre * map.zoom).distance_to(open_centre) < 1.0, "the view was not kept in the open part")
	# A real finger swipe far to the left stops with the map's edge at the panel, not at the screen's edge.
	map._zoom_at(open_centre, 1.0)
	map.map_rect.position.x = 515.0 - map.map_rect.size.x * map.zoom + 40.0
	var touch := InputEventScreenTouch.new()
	touch.position = Vector2(450, 206)
	touch.pressed = true
	Input.parse_input_event(touch)
	var drag := InputEventScreenDrag.new()
	drag.position = Vector2(150, 206)
	Input.parse_input_event(drag)
	touch = touch.duplicate()
	touch.position = drag.position
	touch.pressed = false
	Input.parse_input_event(touch)
	await process_frame
	await process_frame
	var right: float = map.map_rect.position.x + map.map_rect.size.x * map.zoom
	_expect(is_equal_approx(right, 515.0), "the map's right edge stops at %.0f, not at the panel" % right)
	map.set_view_insets(0.0, 0.0)
	_expect(map.map_rect.position.x + map.map_rect.size.x * map.zoom >= 914.0, "no insets left a gap at the right")
	print("map_insets_test: %d failure(s)" % _failures)
	quit(mini(_failures, 1))


func _expect(ok: bool, message: String) -> void:
	if not ok:
		_failures += 1
		push_error(message)
