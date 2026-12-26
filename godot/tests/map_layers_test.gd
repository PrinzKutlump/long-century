extends SceneTree
## Round 7b: capital stars sit on the map; houses and railways show only when the shell asks.

var _failures := 0


func _initialize() -> void:
	create_timer(60.0).timeout.connect(func() -> void: quit(1))
	_run.call_deferred()


func _run() -> void:
	root.size = Vector2i(915, 412)
	var map = load("res://map/map.tscn").instantiate()
	root.add_child(map)
	await process_frame
	var links: Array = map.buildings._links
	_expect(not links.is_empty(), "no neighbouring provinces for railways")
	var provinces: Array = [{"id": links[0][0], "rail": 1}, {"id": links[0][1], "rail": 1}]
	map.set_campaign_view({"country": "OTT", "provinces": provinces})
	map.focus(map.buildings._centres[links[0][0]], map.fit_scale * 6.0)
	_expect(not map.buildings.visible, "houses show before the Economy page asks")
	map.set_buildings_shown(true)
	_expect(map.buildings.visible and map.buildings._mesh != null, "houses and rails do not show when asked")
	var three: Dictionary = {}
	for link: Array in links:
		for id: String in link:
			if three.size() < 12:
				three[id] = true
	_expect(map.buildings.rail_lines(three).size() < three.size(), "railways are drawn as a web")
	var with_rail: int = map.buildings._mesh.surface_get_array_len(0)
	map.set_buildings_shown(false)
	_expect(not map.buildings.visible, "houses stay after the page closes")
	map.focus_capital()
	_expect(map.stars.visible and not map.stars.spots().is_empty(), "no capital star on the player's capital")
	var before: int = map.stars.spots().size()
	map.land.fill_owner.fill(0)
	_expect(map.stars.spots().is_empty() and before > 0, "a star stays on a capital its nation no longer holds")
	map.focus(Vector2(100, 100), map.fit_scale)
	_expect(not map.stars.visible, "stars show on the world view")
	_expect(map.stars.texture != null and map.stars.texture.get_width() == 64, "stars have no 64 pixel picture")
	var limit = root.get_node("FrameLimit")
	limit.enabled = true
	await create_timer(2.5).timeout
	_expect(Engine.max_fps == 30, "paused idle game is not limited to 30 fps")
	for pressed: bool in [true, false]:
		var touch := InputEventScreenTouch.new()
		touch.index = 0
		touch.position = Vector2(200, 100)
		touch.pressed = pressed
		Input.parse_input_event(touch)
		await process_frame
		await process_frame
	_expect(Engine.max_fps == 60, "touching the paused game does not raise the limit to 60 fps")
	root.get_node("CampaignHost").call("ClockResume")
	await create_timer(2.5).timeout
	_expect(Engine.max_fps == 60, "running game is not limited to 60 fps")
	root.get_node("CampaignHost").call("ClockPause")
	limit.enabled = false
	Engine.max_fps = 0
	print("map_layers_test: %d vertices, %d failure(s)" % [with_rail, _failures])
	quit(0 if _failures == 0 else 1)


func _expect(condition: bool, message: String) -> void:
	if not condition:
		_failures += 1
		push_error(message)
