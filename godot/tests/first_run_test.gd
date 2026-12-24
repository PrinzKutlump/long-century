extends SceneTree

## The first minutes in one run with real taps: title, nation choice, the three guided steps, then a war
## (its own scene on the map) that arrives while a tip is showing. FIRST_RUN_SHOTS=<folder> saves a picture at each point.

const TITLE = preload("res://ui/title.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
const PREFERENCES := "user://guide.cfg"

var _failures: Array[String] = []
var _shots := OS.get_environment("FIRST_RUN_SHOTS")
var _host: Node
var _shell: Control
var _guide: Control


func _initialize() -> void:
	create_timer(120.0).timeout.connect(func() -> void:
		printerr("first_run_test: timed out")
		quit(1))
	call_deferred("_run")


func _run() -> void:
	Input.set_emulate_touch_from_mouse(true)
	root.size = Vector2i(915, 412)
	root.content_scale_size = Vector2i(915, 412)
	TranslationServer.add_translation(ENGLISH)
	_host = root.get_node("CampaignHost")
	DirAccess.remove_absolute(PREFERENCES)
	change_scene_to_packed(TITLE)
	await scene_changed
	await create_timer(0.6).timeout
	await _shot("1-title")
	await _tap("NewGame")
	await create_timer(0.6).timeout
	await _shot("2-nations")
	await _tap("Start")
	for frame in 600:
		if current_scene != null and current_scene.has_method("clock_step_now"):
			break
		await process_frame
	_shell = current_scene as Control
	if _shell == null or not _shell.has_method("clock_step_now"):
		_failures.append("Start did not open the game")
		_finish()
		return
	_guide = _shell.get("_guide")
	await create_timer(1.0).timeout
	_expect(_guide.get("step") == 0, "a new game did not start the guide")
	await _guided()
	await _war_over_a_tip()
	_finish()


func _guided() -> void:
	await _shot("3-step1")
	await _tap_at(_shell.get_node("Rail/Economy"))
	await create_timer(0.6).timeout
	await _tap_point((_guide.get("_ring") as Rect2).get_center())
	await create_timer(0.4).timeout
	await _tap("BuildAll")
	await create_timer(0.4).timeout
	_expect(_guide.get("step") == 1, "building did not finish step 1")
	await _tap_at(_shell.get_node("Rail/Reform"))
	await create_timer(0.5).timeout
	await _tap("Tab_research")
	await create_timer(0.4).timeout
	await _tap("Pick")
	await create_timer(0.4).timeout
	_expect(_guide.get("step") == 2, "studying did not finish step 2")
	await _tap_at(_shell.get_node("Sheet/Body/Header/Close"))
	await create_timer(0.4).timeout
	await _shot("4-step3")
	await _tap_at(_speed("Speed2"))  # not the lit key: any speed starts time
	await create_timer(0.4).timeout
	_expect(not _paused(), "a speed key did not start time")
	_expect(_guide.get("step") == -1, "the guide did not end")


func _war_over_a_tip() -> void:
	_guide.set("tip_gap", 0.2)
	await create_timer(0.8).timeout
	var bubble: Control = _guide.get("bubble")
	var tip: String = _guide.get("tip")
	_expect(tip != "" and bubble.visible, "no tip to interrupt")
	await _shot("5-tip")
	var view: Dictionary = _host.call("GetCampaignView")
	view["world"]["wars"].append({"id": "t1", "att": ["RUS"], "def": ["OTT"], "ws": 0})
	view["nation"]["war"].append("t1")
	_shell.call("set_campaign_view", view)
	await create_timer(0.5).timeout
	var war := _shell.get("_war") as Control
	_expect(war.visible and _paused(), "the war did not stop time")
	_expect(not bubble.visible, "a tip stayed over the war scene")
	await create_timer(3.0).timeout  # the bar rises once the camera has arrived
	await _shot("6-war")
	await _tap("Later")
	await create_timer(0.4).timeout
	await _tap_at(_speed("Speed1"))
	await create_timer(0.6).timeout
	_expect(not war.visible and not _paused(), "the war scene did not give the screen back")
	_expect(_guide.get("tip") == tip and bubble.visible, "the tip did not come back after the war scene")


func _finish() -> void:
	_host.call("ClockPause")
	DirAccess.remove_absolute(PREFERENCES)
	for failure in _failures:
		printerr("FAIL: " + failure)
	print("first_run_test: %d failure(s)" % _failures.size())
	quit(0 if _failures.is_empty() else 1)


func _paused() -> bool:
	return bool(_host.call("ClockState").get("paused", true))


func _speed(key: String) -> Control:
	return (_shell.get("_speed_bar") as Control).get_node(key) as Control


func _tap(node_name: String) -> void:
	await _tap_at(current_scene.find_child(node_name, true, false) as Control)


func _tap_at(control: Control) -> void:
	_expect(control != null and control.is_visible_in_tree(), "nothing to tap")
	if control != null:
		await _tap_point(control.get_global_rect().get_center())


func _tap_point(at: Vector2) -> void:
	for pressed: bool in [true, false]:
		var touch := InputEventScreenTouch.new()
		touch.position = root.get_final_transform() * at
		touch.pressed = pressed
		Input.parse_input_event(touch)
		for frame in 3:
			await process_frame


func _shot(shot: String) -> void:
	if _shots != "":
		await RenderingServer.frame_post_draw
		root.get_texture().get_image().save_png("%s/%s.png" % [_shots, shot])


func _expect(ok: bool, message: String) -> void:
	if not ok:
		_failures.append(message)
