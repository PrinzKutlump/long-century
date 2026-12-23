extends SceneTree

## B609: the Economy, Works and Research menus answer real fingers. Every action here is an
## InputEventScreenTouch or InputEventScreenDrag sent through the input pipeline, never a direct signal.

const SHELL = preload("res://ui/shell.tscn")

var failures: Array[String] = []
var shell: Control
var host: Node
var scroll: ScrollContainer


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
		await _start(target)
		await _economy(str(target))
		await _works(str(target), target)
		await _research(str(target))
		shell.queue_free()
		await _frames(3)
	_finish()


func _start(target: Vector2i) -> void:
	host.call("StartNewGame", 7, "OTT")
	root.size = target
	root.content_scale_size = target
	shell = SHELL.instantiate()
	root.add_child(shell)
	await _frames(3)
	shell.set_campaign_view(host.call("GetCampaignView"))
	await _frames(3)
	scroll = shell.get_node("Sheet/Body/Scroll")


func _nation() -> Dictionary:
	return host.call("GetCampaignView")["nation"]


func _page() -> Control:
	return shell.get("_campaign_page")


func _find(node_name: String) -> Control:
	var found := _page().find_child(node_name, true, false) as Control
	if found == null:
		failures.append("missing control " + node_name)
	return found


func _open(rail: String, context: String) -> bool:
	await _tap(shell.get_node("Rail/Items/" + rail))
	await _frames(3)
	var open := _page() != null and (shell.get_node("Sheet") as Control).visible
	_expect(open, "%s: a tap on the %s rail icon did not open the page" % [context, rail])
	if open:
		_expect(_page().size.x <= scroll.size.x + 1,
			"%s: %s is wider than the screen (%d > %d)" % [context, rail, _page().size.x, scroll.size.x])
	return open


func _economy(context: String) -> void:
	if not await _open("Economy", context):
		return
	_expect(_page().find_child("NationalIncome", true, false) != null, context + ": no income tile")
	await _swipe(scroll.get_global_rect().get_center(), Vector2(0, -150))
	_expect(scroll.scroll_vertical > 60, context + ": a finger swipe did not scroll Economy")
	var policy := _find("Policy_industry")
	await _reveal(policy)
	await _tap(policy)
	await _frames(4)
	_expect(str(_nation().get("importPolicy", "")) == "industry", context + ": a tap did not set the import policy")
	scroll.scroll_vertical = 0
	await _frames(2)
	await _tap(_find("Jump2"))
	await _frames(2)
	_expect(scroll.scroll_vertical > 100, context + ": the Industry pill did not jump down the page")


func _works(context: String, target: Vector2i) -> void:
	if not await _open("Works", context):
		return
	var chips := _find("Chips") as ScrollContainer
	await _reveal(chips)
	var sideways := chips.scroll_horizontal
	await _swipe(chips.get_global_rect().get_center(), Vector2(-200 if sideways < 600 else 200, 0))
	_expect(chips.scroll_horizontal != sideways, context + ": the building chips did not swipe sideways")
	var before := scroll.scroll_vertical
	await _swipe(chips.get_global_rect().get_center(), Vector2(0, -120))
	_expect(scroll.scroll_vertical > before + 40, context + ": a swipe up from the chips did not scroll Works")

	var rows := _page().find_child("Rows", true, false)
	_expect(rows != null and rows.get_child_count() > 2, context + ": Works offers no provinces")
	if rows == null:
		return
	var row := rows.get_child(0) as Button
	_expect(not row.disabled, context + ": the first Works row cannot be ticked")
	await _reveal(row)
	await _tap(row)
	await _frames(3)
	var basket: RefCounted = _page().get("basket")
	_expect(basket.get("orders").size() == 1, context + ": a tap on a province did not tick it")
	var review := _find("Review")
	await _tap(review)
	await _frames(3)
	var confirm := _page().find_child("Confirm", true, false) as Control
	_expect(confirm != null, context + ": Review did not open")
	if confirm == null:
		return
	_expect(Rect2(Vector2.ZERO, target).encloses(confirm.get_global_rect()), context + ": Confirm is off screen")
	await _tap(confirm)
	await _frames(6)
	var waiting: Dictionary = host.call("MenuData", "works")
	_expect(waiting["orders"]["going"].size() == 1, context + ": Confirm did not start the building")

	scroll.scroll_vertical = 0
	await _frames(2)
	await _tap(_find("View_ord"))
	await _frames(3)
	_expect(_page().find_child("Orders_going", true, false) != null, context + ": the Orders view did not open")
	for view: String in ["View_grid", "View_prov", "View_bld"]:
		scroll.scroll_vertical = 0
		await _frames(2)
		await _tap(_find(view))
		await _frames(3)
		_expect(_page().size.x <= scroll.size.x + 1, "%s: %s is wider than the screen" % [context, view])


func _research(context: String) -> void:
	if not await _open("Research", context):
		return
	var start := _find("StartPick")
	await _reveal(start)
	await _tap(start)
	await _frames(4)
	_expect(_nation().get("res") != null, context + ": a tap did not start the minister's pick")
	var page := _page()
	var queue := page.find_children("Enqueue", "Button", true, false).filter(
		func(button): return not button.disabled and button.is_visible_in_tree())
	_expect(not queue.is_empty(), context + ": no study can be queued")
	if queue.is_empty():
		return
	await _reveal(queue[0])
	await _tap(queue[0])
	await _frames(4)
	_expect((_nation().get("resQ", []) as Array).size() == 1, context + ": a tap did not queue the study")


## Scrolls the sheet so the control sits clear of the pinned pills and the basket bar.
func _reveal(control: Control) -> void:
	var offset := control.global_position.y - scroll.global_position.y + scroll.scroll_vertical
	scroll.scroll_vertical = int(offset - 90)
	await _frames(3)


func _tap(control: Control) -> void:
	if control == null:
		return
	var at := control.get_global_rect().get_center()
	await _touch(at, true)
	await _touch(at, false)
	await _frames(1)


func _touch(at: Vector2, pressed: bool) -> void:
	var event := InputEventScreenTouch.new()
	event.index = 0
	event.position = at
	event.pressed = pressed
	Input.parse_input_event(event)
	await _frames(2)


func _swipe(from: Vector2, by: Vector2) -> void:
	await _touch(from, true)
	var last := from
	for step in range(1, 11):
		var drag := InputEventScreenDrag.new()
		drag.index = 0
		drag.position = from + by * step / 10.0
		drag.relative = drag.position - last
		last = drag.position
		Input.parse_input_event(drag)
		await _frames(1)
	await _touch(from + by, false)
	await create_timer(0.6).timeout


func _frames(count: int) -> void:
	for index in count:
		await process_frame


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)


func _finish() -> void:
	for failure in failures:
		push_error(failure)
	print("menus_old_look_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)
