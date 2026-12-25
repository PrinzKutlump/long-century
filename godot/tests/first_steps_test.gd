extends SceneTree

## Round 9: the three guided steps done for real with touch events, "Skip the guide", time standing still
## while a step waits, the bubble never over what it points at, and tips that show once.

const SHELL = preload("res://ui/shell.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
const PREFERENCES := "user://guide.cfg"

var _failures: Array[String] = []
var _shell: Control
var _host: Node
var _guide: Control
var _shots := OS.get_environment("FIRST_STEPS_SHOTS")
var _screen := Vector2i(915, 412)


func _initialize() -> void:
	create_timer(150.0).timeout.connect(func():
		printerr("first_steps_test: timed out")
		quit(1))
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	_host = root.get_node("CampaignHost")
	for size: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		_screen = size
		await _guided_run()
		if size.x == 915:
			await _tips_run()
		_close()
		await _frames(2)
	await _skip_run()
	await _serbian_run()
	DirAccess.remove_absolute(PREFERENCES)
	for failure in _failures:
		printerr("FAIL: " + failure)
	print("first_steps_test: %d failure(s)" % _failures.size())
	quit(0 if _failures.is_empty() else 1)


func _open(nation := "OTT") -> void:
	_host.call("StartNewGame", 7, nation)
	root.size = _screen
	root.content_scale_size = _screen
	_shell = SHELL.instantiate()
	root.add_child(_shell)
	current_scene = _shell
	_shell.call("set_campaign_view", _host.call("GetCampaignView"))
	_guide = _shell.get("_guide")
	await create_timer(0.5).timeout


func _close() -> void:
	_shell.free()


func _guided_run() -> void:
	DirAccess.remove_absolute(PREFERENCES)
	await _open()
	var bubble: Control = _guide.get("bubble")

	_expect(_guide.get("step") == 0 and bubble.visible, "no first step on a new game")
	await _check("1-economy", _node("Rail/Economy"))
	# Time cannot be started while a step waits.
	await _tap_node(_speed("Speed1"))
	await _frames(3)
	_expect(bool(_host.call("ClockState").paused), "time ran while step 1 waited")

	await _tap_node(_node("Rail/Economy"))
	await create_timer(0.6).timeout
	var page: Control = _shell.get("_campaign_page")
	var tag: Rect2 = _guide.get("_ring")
	_expect(tag.has_area(), "no price tag is lit")
	await _check("1-tag", null)
	await _tap(tag.get_center())
	await create_timer(0.4).timeout
	_expect(not page.chosen.is_empty(), "the lit price tag did not choose a province")
	var build := _find("BuildAll")
	await _check("1-pay", build)
	await _tap_node(build)
	await create_timer(0.4).timeout

	_expect(_guide.get("step") == 1, "building did not finish step 1: step %d" % _guide.get("step"))
	await _check("2-reform", _node("Rail/Reform"))
	await _tap_node(_node("Rail/Reform"))
	await create_timer(0.5).timeout
	await _check("2-tab", _find("Tab_research"))
	await _tap_node(_find("Tab_research"))
	await create_timer(0.4).timeout
	await _check("2-pick", _find("Pick"))
	await _tap_node(_find("Pick"))
	await create_timer(0.4).timeout

	_expect(_guide.get("step") == 2, "starting a study did not finish step 2: step %d" % _guide.get("step"))
	await _check("3-close", _node("Sheet/Body/Header/Close"))
	await _tap_node(_node("Sheet/Body/Header/Close"))
	await create_timer(0.4).timeout
	_expect(bool(_host.call("ClockState").paused), "time started before the player asked")
	await _check("3-start", _speed("Speed1"))
	await _tap_node(_speed("Speed1"))
	await create_timer(0.4).timeout
	_expect(not bool(_host.call("ClockState").paused), "tapping 1x did not start time")
	_expect(_guide.get("step") == -1, "the guide did not end")
	_host.call("ClockPause")


func _tips_run() -> void:
	_guide.set("tip_gap", 0.2)
	await create_timer(0.8).timeout
	var seen: Array[String] = []
	for turn in 6:
		var tip: String = _guide.get("tip")
		if tip == "":
			break
		_expect(not tip in seen, "the tip %s came back" % tip)
		seen.append(tip)
		await _check("tip-" + tip, null)
		await _tap_node(_guide.get("bubble").find_child("BubbleButton", true, false))
		await create_timer(0.6).timeout
	_expect("army" in seen and "flag" in seen, "map tips missing: %s" % [seen])
	for pair: Array in [["World", ""], ["Army", "front"]]:
		await _tap_node(_node("Rail/" + pair[0]))
		await create_timer(1.0).timeout
		var tip: String = _guide.get("tip")
		if tip != "":
			seen.append(tip)
			await _check("tip-" + tip, null)
			await _tap_node(_guide.get("bubble").find_child("BubbleButton", true, false))
			await create_timer(0.6).timeout
			tip = _guide.get("tip")
			if tip != "":
				seen.append(tip)
				await _check("tip-" + tip, null)
				await _tap_node(_guide.get("bubble").find_child("BubbleButton", true, false))
		await _tap_node(_node("Sheet/Body/Header/Close"))
		await create_timer(0.4).timeout
	_expect("paused" in seen and "front" in seen, "panel tips missing: %s" % [seen])
	# Once each: a second look at the same things stays quiet.
	await _tap_node(_node("Rail/Army"))
	await create_timer(1.0).timeout
	_expect(_guide.get("tip") == "", "a tip showed twice: %s" % _guide.get("tip"))
	print("tips seen: ", seen)


func _skip_run() -> void:
	DirAccess.remove_absolute(PREFERENCES)
	_screen = Vector2i(915, 412)
	await _open()
	await _tap_node(_guide.get("bubble").find_child("BubbleButton", true, false))
	await create_timer(0.3).timeout
	_expect(_guide.get("step") == -1, "Skip the guide did not end the guide")
	await _tap_node(_speed("Pause"))
	await create_timer(0.3).timeout
	_expect(not bool(_host.call("ClockState").paused), "time did not run after skipping")
	_close()
	await _frames(2)
	await _open()
	_expect(_guide.get("step") == -1, "a skipped guide came back on the next game")
	_shell.call("open_campaign_page", "guide")
	await create_timer(0.4).timeout
	var again := _node("Sheet").find_children("*", "Button", true, false).filter(
		func(b: Button): return b.text == tr("GN_SHOW_TIPS"))
	_expect(again.size() == 1, "no Show tips again button on the Guide page")
	if again.size() == 1:
		(again[0] as Button).pressed.emit()
		await create_timer(0.3).timeout
		_expect(_guide.get("step") == 0, "Show tips again did not bring the guide back")
	_close()


# _tap sends a real InputEventScreenTouch; the Serbian run uses it.
func _serbian_run() -> void:
	DirAccess.remove_absolute(PREFERENCES)
	_screen = Vector2i(844, 390)
	await _open("SER")
	var bubble: Control = _guide.get("bubble")
	_expect(_guide.get("step") == 0 and bubble.visible, "SER: no first step on a new game")
	await _tap_node(_node("Rail/Economy"))
	await create_timer(0.6).timeout
	var page: Control = _shell.get("_campaign_page")
	_expect(page.kind == "school", "SER: the build page opened on %s, not the affordable school" % page.kind)
	var tag: Rect2 = _guide.get("_ring")
	_expect(tag.has_area(), "SER: no price tag is lit")
	await _check("SER-1-tag", null)
	await _tap_node(_find("Kind_fort"))
	await _frames(10)
	_expect(page.kind == "fort", "SER: the guide changed the player's kind to %s" % page.kind)
	await _tap_node(_find("Kind_school"))
	await create_timer(0.4).timeout
	_expect(page.kind == "school", "SER: the School button did not choose school")
	var tag2: Rect2 = _guide.get("_ring")
	_expect(tag2.has_area(), "SER: no price tag is lit after choosing school")
	var before: Array = _buildings(_host.call("GetCampaignView"))
	_expect(before.is_empty(), "SER: SRB already had buildings before the touch: %s" % [before])
	await _tap(tag2.get_center())
	await create_timer(0.4).timeout
	_expect(not page.chosen.is_empty(), "SER: the lit price tag did not choose a province")
	_expect(page.kind == "school", "SER: the pay step is not for the school: %s" % page.kind)
	var quotes: Dictionary = _host.call("BuildQuotes", "school")
	var treasury := float(quotes.get("treasury", 0.0))
	var row: Dictionary = (quotes.get("rows", {}) as Dictionary).get(page.chosen[0], {})
	_expect(float(row.get("cost", INF)) <= treasury,
		"SER: the chosen school costs %s of %s" % [row.get("cost"), treasury])
	var build := _find("BuildAll")
	await create_timer(0.2).timeout
	var pay := tr("FS_BUILD_PAY")
	_expect(pay == "Tap the Build button. It is paid bit by bit while the work goes on.",
		"FS_BUILD_PAY is not the new sentence: %s" % pay)
	_expect((bubble.get("body") as Label).text == pay, "SER: pay bubble says %s" % (bubble.get("body") as Label).text)
	await _check("SER-2-pay", build)
	await _tap_node(build)
	await create_timer(0.4).timeout
	var after: Array = _buildings(_host.call("GetCampaignView"))
	_expect(after.size() == 1 and str((after[0] as Dictionary).get("b", "")) == "school",
		"SER: building did not add one school: %s" % [after])
	_expect(_guide.get("step") == 1, "SER: building did not finish step 1: step %d" % _guide.get("step"))
	_close()
	await _frames(2)


func _buildings(view: Dictionary) -> Array:
	var construction: Dictionary = view.get("construction", {})
	var buildings: Dictionary = construction.get("buildings", {})
	return buildings.get("SRB", [])


## The bubble is on screen and clear of what it points at.
func _check(shot: String, target: Control) -> void:
	var bubble: Control = _guide.get("bubble")
	_expect(bubble.visible, "%s: no bubble" % shot)
	var box := bubble.get_global_rect()
	_expect(Rect2(Vector2.ZERO, Vector2(_screen)).grow(1.0).encloses(box), "%s: bubble off screen %s" % [shot, box])
	var aim: Rect2 = bubble.get("target")
	_expect(not box.intersects(aim), "%s: the bubble %s covers its target %s" % [shot, box, aim])
	if target != null:
		var rect := target.get_global_rect()
		_expect((_guide.get("_ring") as Rect2).is_equal_approx(rect), "%s: the ring is not on the thing to tap" % shot)
		_expect(not box.intersects(rect), "%s: the bubble covers the thing to tap" % shot)
	if _shots != "":
		await RenderingServer.frame_post_draw
		root.get_texture().get_image().save_png("%s/%d-%s.png" % [_shots, _screen.x, shot])


func _node(path: String) -> Control:
	return _shell.get_node(path) as Control


func _find(node_name: String) -> Control:
	return _node("Sheet").find_child(node_name, true, false) as Control


func _speed(node_name: String) -> Control:
	return (_shell.get("_speed_bar") as Control).get_node(node_name) as Control


func _tap_node(control: Control) -> void:
	_expect(control != null and control.is_visible_in_tree(), "nothing to tap")
	if control != null:
		await _tap(control.get_global_rect().get_center())


func _tap(at: Vector2) -> void:
	for pressed: bool in [true, false]:
		var touch := InputEventScreenTouch.new()
		touch.index = 0
		touch.position = at
		touch.pressed = pressed
		Input.parse_input_event(touch)
		await _frames(2)


func _frames(count: int) -> void:
	for i in count:
		await process_frame


func _expect(ok: bool, message: String) -> void:
	if not ok:
		_failures.append(message)
