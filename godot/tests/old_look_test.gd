extends SceneTree

## B597: the old-look frame answers real fingers. Every action here is an InputEventScreenTouch or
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
	host.call("StartNewGame", 7, "OTT")
	root.size = target
	root.content_scale_size = target
	shell = SHELL.instantiate()
	root.add_child(shell)
	await _frames(3)
	shell.set_campaign_view(host.call("GetCampaignView"))
	await _frames(3)
	var sheet := shell.get_node("Sheet") as Control

	await _tap(shell.get_node("Rail/Items/Government"))
	_expect(sheet.visible, context + ": a tap on the Government rail icon did not open the page")
	var page: Control = shell.get("_campaign_page")
	if page == null:
		failures.append(context + ": no politics page")
		shell.queue_free()
		return
	var scroll := shell.get_node("Sheet/Body/Scroll") as ScrollContainer
	# Swipe starting on a button: the list must still move.
	var pill := page.find_child("JumpPolitical", true, false) as Control
	await _swipe(pill.get_global_rect().get_center(), Vector2(0, -150))
	_expect(scroll.scroll_vertical > 60, context + ": a finger swipe over a button did not scroll Politics")
	var before := scroll.scroll_vertical
	await _swipe(Vector2(target.x * 0.6, target.y - 60), Vector2(0, -150))
	_expect(scroll.scroll_vertical > before + 60, context + ": a finger swipe over text did not scroll Politics")
	var pinned := page.find_child("PinnedJumpbar", true, false) as Control
	_expect(pinned != null and pinned.visible, context + ": the jump pills did not stay at the top")
	if pinned != null:
		var first := pinned.get_child(0).get_child(0) as Control
		await _tap(first)
		_expect(scroll.scroll_vertical < before + 60, context + ": the Government pill did not jump back")

	await _decide(context, scroll)

	await _tap(shell.get_node("Rail/Items/Atlas"))
	_expect(not sheet.visible, context + ": the Atlas icon did not return to the map")
	await _tap(shell.get_node("TopStrip/Gauges/Menu"))
	_expect(sheet.visible and shell.get("_campaign_page") is GridContainer, context + ": chronicle button opens no menu")
	await _tap(shell.get_node("Rail/Items/Atlas"))
	var holder := shell.get_node("Map") as Control
	var painted := 0.0
	for part: Rect2 in shell.get_node("Background").call("showing"):
		_expect(not part.intersects(holder.get_global_rect()), context + ": parchment is painted under the map")
		painted += part.get_area()
	var shown := float(target.x * target.y) - holder.get_global_rect().get_area()
	_expect(is_equal_approx(painted, shown), context + ": parchment leaves a gap beside the map")
	for button: Control in shell.get_node("MapButtons").get_children():
		_expect(Rect2(Vector2.ZERO, Vector2(target)).encloses(button.get_global_rect()),
			context + ": map button " + button.name + " is off screen")
		_expect(button.size.x >= 44 and button.size.y >= 44, context + ": " + button.name + " is under 44px")
	await _tap(shell.get_node("MapButtons/Find"))
	_expect(shell.find_child("Finder", true, false) != null, context + ": search opened nothing")
	var close := shell.find_child("FinderClose", true, false) as Control
	if close != null:
		await _tap(close)
	_expect(shell.find_child("Finder", true, false) == null, context + ": search did not close")

	var month := int(host.call("GetCampaignView").get("month", -1))
	await _tap(shell.get_node("TopStrip/Gauges/EndMonth"))
	_expect(int(host.call("GetCampaignView").get("month", -1)) == month + 1, context + ": End month did not run one month")
	for node: Control in [shell.get_node("TopStrip"), shell.get_node("Rail"), shell.get_node("SpeedBar/Pause")]:
		_expect(Rect2(Vector2.ZERO, Vector2(target)).encloses(node.get_global_rect()), context + ": " + node.name + " overflows")
	shell.queue_free()
	await _frames(3)


## The Decisions card and "Choose the government": a finger takes a decision and picks a party.
func _decide(context: String, scroll: ScrollContainer) -> void:
	await _bring(scroll, "Party_CON")
	await _tap(shell.get("_campaign_page").find_child("Party_CON", true, false))
	_expect(str(host.call("GetCampaignView")["nation"]["ideo"]) == "CON", context + ": tapping a party did not change the government")
	await _bring(scroll, "Decision_const")
	var row: Node = shell.get("_campaign_page").find_child("Decision_const", true, false)
	await _tap(row.find_child("Take", true, false))
	var confirm := shell.find_child("DialogConfirm", true, false) as Control
	_expect(confirm != null, context + ": Enact opened no confirm sheet")
	if confirm != null:
		await _tap(confirm)
	_expect(str(host.call("GetCampaignView")["nation"]["gov"]) == "const", context + ": the decision was not taken")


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
	print("old_look_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)
