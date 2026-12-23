extends SceneTree

## B606: Military, Diplomacy and Trade answer real fingers. Every action here is an InputEventScreenTouch or
## InputEventScreenDrag sent through the input pipeline, never a direct signal.

const SHELL = preload("res://ui/shell.tscn")

var failures: Array[String] = []
var shell: Control
var host: Node


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	host = root.get_node_or_null("CampaignHost")
	if host == null:
		failures.append("campaign host was not started")
		_finish()
		return
	# Makes ScrollContainer treat this machine as a touchscreen, as a phone is.
	Input.emulate_touch_from_mouse = true
	for target: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		await _check(target)
	_finish()


func _check(target: Vector2i) -> void:
	var context := str(target)
	host.call("StartNewGame", 7, "GBR")
	root.size = target
	root.content_scale_size = target
	shell = SHELL.instantiate()
	root.add_child(shell)
	await _frames(3)
	shell.set_campaign_view(host.call("GetCampaignView"))
	await _frames(3)
	await _military(context, target)
	await _diplomacy(context, target)
	await _trade(context, target)
	shell.queue_free()
	await _frames(3)


func _open(page: String) -> ScrollContainer:
	shell.open_campaign_page(page)
	await _frames(4)
	return shell.get_node("Sheet/Body/Scroll") as ScrollContainer


func _page() -> Control:
	return shell.get("_campaign_page")


func _view() -> Dictionary:
	return host.call("GetCampaignView")


## Scrolls a control into sight, then taps it.
func _press(context: String, scroll: ScrollContainer, node: Node, what: String) -> void:
	if node == null:
		failures.append("%s: %s is missing" % [context, what])
		return
	scroll.scroll_vertical += int((node as Control).get_global_rect().position.y - scroll.global_position.y - 90)
	await _frames(4)
	await _tap(node)
	await _frames(3)


func _find(path: Array) -> Node:
	var node: Node = shell
	for name: String in path:
		if node == null:
			return null
		node = node.find_child(name, true, false)
	return node


func _fits(context: String, scroll: ScrollContainer) -> void:
	_expect(_page().size.x <= scroll.size.x + 1, context + ": the page is wider than the screen")


func _military(context: String, target: Vector2i) -> void:
	var scroll := await _open("mil")
	_fits(context + " military", scroll)
	await _swipe(Vector2(target.x * 0.6, target.y - 60), Vector2(0, -150))
	_expect(scroll.scroll_vertical > 60, context + ": a finger swipe did not scroll Military")
	await _press(context, scroll, _find(["Recruit_inf"]), "the Recruit button")
	_expect(_view()["menus"]["military"]["queue"].size() == 1, context + ": Recruit raised no brigade")
	await _press(context, scroll, _find(["Stance_dig"]), "the Dig in chip")
	_expect(_view()["menus"]["military"]["theatres"][0]["st"] == "dig", context + ": the stance did not change")
	await _press(context, scroll, _find(["Mission_patrol"]), "the Patrol chip")
	_expect(_view()["menus"]["military"]["seas"]["rows"].any(func(row: Dictionary) -> bool: return row["m"] == "patrol"),
		context + ": the sea mission did not change")
	await _press(context, scroll, _find(["MoveBrigades"]), "Move brigades")
	_expect(_find(["MoveSheet"]) != null, context + ": Move brigades opened no sheet")
	if _find(["MoveSheet"]) != null:
		await _tap(_find(["MoveSheet", "More_inf"]))
		await _tap(_find(["MoveSheet", "DialogConfirm"]))
		await _frames(3)
		_expect(_find(["MoveSheet"]) == null, context + ": the move sheet did not close")
	await _press(context, scroll, _find(["Mobilise"]), "Mobilise")
	_expect(_find(["DialogConfirm"]) != null, context + ": Mobilise did not ask first")
	if _find(["DialogConfirm"]) != null:
		await _tap(_find(["DialogConfirm"]))
		await _frames(3)
		_expect(int(_view()["military"]["mobilization"]["st"]) == 1, context + ": the army did not mobilise")


func _diplomacy(context: String, target: Vector2i) -> void:
	var scroll := await _open("dip")
	_fits(context + " diplomacy", scroll)
	await _swipe(Vector2(target.x * 0.6, target.y - 60), Vector2(0, -150))
	_expect(scroll.scroll_vertical > 60, context + ": a finger swipe did not scroll Diplomacy")
	await _press(context, scroll, _find(["Power_FRA", "Open"]), "France in the powers list")
	var back := _find(["Back"])
	_expect(back != null, context + ": a tap on France opened no page")
	if back == null:
		return
	_fits(context + " nation", scroll)
	var before := float(_view()["nation"]["rel"]["FRA"])
	await _press(context, scroll, _find(["Act_improveDo"]), "Improve")
	_expect(float(_view()["nation"]["rel"]["FRA"]) > before, context + ": Improve did not raise relations")
	await _press(context, scroll, _find(["Back"]), "Back")
	_expect(_find(["Back"]) == null, context + ": Back did not return to the world")
	await _press(context, scroll, _find(["Declare"]), "Declare")
	_expect(_find(["DialogConfirm"]) != null, context + ": Declare did not ask first")
	if _find(["DialogConfirm"]) != null:
		await _tap(_find(["DialogConfirm"]))
		await _frames(3)
		_expect(not _view()["nation"]["war"].is_empty(), context + ": war was not declared")
		await _press(context, scroll, _find(["Peace_concede"]), "Concede")
		await _tap(_find(["DialogConfirm"]))
		await _frames(3)
		_expect(_view()["nation"]["war"].is_empty(), context + ": conceding did not end the war")


func _trade(context: String, target: Vector2i) -> void:
	var scroll := await _open("trade")
	_fits(context + " trade", scroll)
	await _swipe(Vector2(target.x * 0.6, target.y - 60), Vector2(0, -150))
	_expect(scroll.scroll_vertical > 60, context + ": a finger swipe did not scroll Trade")


func _bring(scroll: ScrollContainer, node_name: String) -> void:
	var node := shell.get("_campaign_page").find_child(node_name, true, false) as Control
	if node == null:
		failures.append(node_name + " is missing")
		return
	scroll.scroll_vertical += int(node.global_position.y - scroll.global_position.y - 90)
	await _frames(4)


func _frames(count: int) -> void:
	for index in count:
		await process_frame


func _touch(at: Vector2, pressed: bool) -> void:
	var event := InputEventScreenTouch.new()
	event.position = at
	event.pressed = pressed
	Input.parse_input_event(event)
	await _frames(2)


func _tap(control: Control) -> void:
	var at := control.get_global_rect().get_center()
	await _touch(at, true)
	await _touch(at, false)
	await _frames(2)


func _swipe(from: Vector2, by: Vector2) -> void:
	await _touch(from, true)
	var last := from
	for step in range(1, 11):
		var drag := InputEventScreenDrag.new()
		drag.position = from + by * step / 10.0
		drag.relative = drag.position - last
		last = drag.position
		Input.parse_input_event(drag)
		await process_frame
	# Holding still before lifting stops the fling, so the distance is the finger's.
	await _frames(12)
	await _touch(last, false)
	await _frames(30)


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)


func _finish() -> void:
	for failure in failures:
		push_error(failure)
	print("menus_old_look_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)
