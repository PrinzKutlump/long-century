extends SceneTree

## PLAY4d (#2081): the Declare war button, its claim list, confirm panel and coalition warning.
## O7 (#2189): the tabs, the end-alliance buttons and the redraw test; new buttons take a real finger
## (InputEventScreenTouch), not pressed.emit().

const DIPLOMACY_SHEET = preload("res://ui/diplomacy_sheet.gd")
const ENGLISH = preload("res://ui/strings.en.translation")

const ACTIONS := {
	"Improve relations": "improveDo", "Alliance": "ally",
	"Guarantee": "guarantee", "Build influence": "influenceDo",
}

var failures: Array[String] = []


func _initialize() -> void:
	create_timer(90.0).timeout.connect(func() -> void:
		push_error("diplomacy_war_test timed out")
		quit(1))
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	_check_no_claim()
	_check_confirm_flow()
	_check_coalition_threshold()
	await _check_world_page()
	for failure in failures:
		push_error(failure)
	print("Declare war sheet: %d failures" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _view(infamy: float, causes: Array) -> Dictionary:
	var fact := {"rel": 5, "relBack": 4, "ally": false, "weGuar": false, "sphere": null,
		"overlord": null, "truce": 0, "atWar": false}
	var nation := {"n": "Switzerland", "overlord": null, "ally": [], "war": [], "truce": {},
		"sphere": null, "rel": {"AAA": 5.0}, "infamy": infamy, "reforms": {}}
	return {"country": "SWI", "month": 1200, "nation": nation,
		"diplomacy": {"facts": {"AAA": fact}, "casusBelli": causes}, "world": {}}


func _claim(infamy: float, index: float, target: String = "AAA") -> Dictionary:
	return {"t": target, "k": "annex", "prov": null, "why": "Ancestral claim", "infamy": infamy, "index": index}


## Two nations, AAA first, so a button that ignores the chosen nation is caught.
func _two_nations(rel_a: float, rel_b: float, ally: Array, causes: Array) -> Dictionary:
	var view := _view(3.0, causes)
	view["nation"]["ally"] = ally
	view["nation"]["rel"] = {"AAA": rel_a, "BBB": rel_b}
	view["diplomacy"]["facts"]["BBB"] = view["diplomacy"]["facts"]["AAA"]
	return view


func _check_no_claim() -> void:
	var diplomacy := DIPLOMACY_SHEET.new()
	diplomacy.exec_command = func(_command: Dictionary) -> Dictionary:
		return {"ok": false, "why": "unused"}
	diplomacy.set_campaign_view(_view(0.0, []))
	var war := _find_button(diplomacy, tr("DIP_WAR_BUTTON"), false)
	_expect(war != null and war.disabled, "no claim: button disabled")
	_expect(_has_line(diplomacy, tr("DIP_WAR_NO_CAUSE")), "no claim: reason is visible text")
	diplomacy.free()


func _check_confirm_flow() -> void:
	var diplomacy := DIPLOMACY_SHEET.new()
	var sent: Array[Dictionary] = []
	diplomacy.exec_command = func(command: Dictionary) -> Dictionary:
		sent.append(command.duplicate())
		return {"ok": true, "txt": "War is declared."}
	diplomacy.set_campaign_view(_view(3.0, [_claim(2.0, 0.0)]))
	var war := _find_button(diplomacy, tr("DIP_WAR_BUTTON"), true)
	_expect(war != null and not war.disabled, "with a claim: button enabled")
	_expect(_find_button(diplomacy, tr("DIP_WAR_NO_CAUSE"), true) == null, "with a claim: no reason shown")
	war.pressed.emit()
	_expect(sent.is_empty(), "pressing the button sends nothing")
	_find_button(diplomacy, tr("DIP_WAR_CLAIM_ROW") % ["Ancestral claim", 2.0], true).pressed.emit()
	_expect(sent.is_empty(), "choosing a claim sends nothing")
	_expect(_has_line(diplomacy, tr("DIP_INFAMY_IF") % [3.0, 2.0]),
		"confirm states infamy now and what taking it adds")
	diplomacy.find_child("ConfirmWar", true, false).pressed.emit()
	_expect(sent == [{"kind": "declareWar", "target": "AAA", "claim": 0.0}], "confirm sends the order once")
	_expect(_has_line(diplomacy, "War is declared."), "war result is shown")
	diplomacy.free()


func _check_coalition_threshold() -> void:
	var diplomacy := DIPLOMACY_SHEET.new()
	diplomacy.exec_command = func(_command: Dictionary) -> Dictionary:
		return {"ok": false, "why": "unused"}
	diplomacy.set_campaign_view(_view(22.9, [_claim(2.2, 0.0)]))
	_find_button(diplomacy, tr("DIP_WAR_BUTTON"), true).pressed.emit()
	_find_button(diplomacy, tr("DIP_WAR_CLAIM_ROW") % ["Ancestral claim", 2.2], true).pressed.emit()
	_expect(_has_line(diplomacy, tr("DIP_WAR_COALITION")), "coalition warning at a total of 25.1")
	diplomacy.set_campaign_view(_view(22.7, [_claim(2.2, 0.0)]))
	_find_button(diplomacy, tr("DIP_WAR_BUTTON"), true).pressed.emit()
	_find_button(diplomacy, tr("DIP_WAR_CLAIM_ROW") % ["Ancestral claim", 2.2], true).pressed.emit()
	_expect(not _has_line(diplomacy, tr("DIP_WAR_COALITION")), "no coalition warning at a total of 24.9")
	diplomacy.free()


## O7 in one page: the tabs by real touch, the end-alliance button, the wrong-button check (each
## button sends its own order for the nation it was given; the claim steps and both Cancels send
## nothing) and the two-tap redraw, where the chosen tab, nations and answer survive by tag, also
## when the relations order of the list changed. Pickers use select() and item_selected.
func _check_world_page() -> void:
	var sent: Array[Dictionary] = []
	var page := await _mounted(_two_nations(5.0, 1.0, ["AAA"], [_claim(2.0, 1.0, "BBB")]),
		func(command: Dictionary) -> Dictionary:
			sent.append(command.duplicate())
			return {"ok": true, "txt": "Order accepted."})
	_expect(_shows(page, "Standing", true) and _shows(page, "Treaties", false), "Standing shows first")
	await _tap(page.find_child("Tab_treaties", true, false) as Button)
	_expect(_shows(page, "Standing", false) and _shows(page, "Treaties", true) and _shows(page, "War", false),
		"the Treaties tab shows its body and hides the others")
	for tab: String in ["Tab_standing", "Tab_treaties", "Tab_war"]:
		var key := page.find_child(tab, true, false) as Control
		_expect(key != null and key.size.x >= 48 and key.size.y >= 48, tab + " is at least 48 wide and high")
	var end := page.find_child("EndAlliance_AAA", true, false) as Button
	_expect(end != null and end.text == tr("DIP_END_ALLIANCE") % "AAA" and end.size.x >= 48 and end.size.y >= 48,
		"each ally gets an end-alliance button that states the cost, at least 48 wide and high")
	await _tap(end)
	_expect(sent == [{"kind": "diplomacy", "action": "unally", "target": "AAA"}],
		"End alliance sends unally for that ally, never ally")
	sent.clear()
	var stance := page.find_child("StanceTarget", true, false) as OptionButton
	var war := page.find_child("WarTarget", true, false) as OptionButton
	for picker: OptionButton in [stance, war]:
		picker.select(1)  # BBB, not the first
		picker.item_selected.emit(1)
	for label: String in ACTIONS:
		await _tap(_find_button(page, label))
		_expect(sent == [{"kind": "diplomacy", "action": ACTIONS[label], "target": "BBB"}],
			"%s sends %s for the chosen nation" % [label, ACTIONS[label]])
		sent.clear()
	await _tap(page.find_child("Tab_war", true, false) as Button)
	_expect(_shows(page, "Standing", false) and _shows(page, "Treaties", false) and _shows(page, "War", true),
		"the War tab shows its body and hides the others")
	stance.select(0)  # AAA in StanceTarget, so a button reading the wrong picker is caught
	stance.item_selected.emit(0)
	var declare := page.find_child("DeclareWar", true, false) as Button
	await _tap(declare)
	_expect(sent.is_empty(), "Declare war sends nothing by itself")
	var row := tr("DIP_WAR_CLAIM_ROW") % ["Ancestral claim", 2.0]
	await _tap(_find_button(page, row))
	_expect(sent.is_empty() and _has_line(page, tr("DIP_INFAMY_IF") % [3.0, 2.0]),
		"choosing a claim sends nothing and the panel states infamy now and what taking it adds")
	await _tap(page.find_child("ConfirmWar", true, false) as Button)
	_expect(sent == [{"kind": "declareWar", "target": "BBB", "claim": 1.0}],
		"Confirm sends declare war for the chosen nation and that claim")
	sent.clear()
	for with_claim: bool in [true, false]:  # the confirm panel's Cancel, then the claim list's
		await _tap(declare)
		if with_claim:
			await _tap(_find_button(page, row))
		await _tap(_find_button(page, tr("DIP_WAR_CANCEL")))
		_expect(sent.is_empty(), "a Cancel button sends nothing")
	await _tap(page.find_child("Tab_treaties", true, false) as Button)
	stance.select(1)  # BBB again, not the first
	stance.item_selected.emit(1)
	await _tap(_find_button(page, "Improve relations"))
	page.set_campaign_view(_two_nations(1.0, 5.0, ["AAA"], [_claim(2.0, 1.0, "BBB")]))  # BBB now first
	await _wait(3)
	stance = page.find_child("StanceTarget", true, false) as OptionButton
	war = page.find_child("WarTarget", true, false) as OptionButton
	_expect(stance.get_item_text(stance.selected) == "BBB", "StanceTarget still shows the chosen nation")
	_expect(war.get_item_text(war.selected) == "BBB", "WarTarget still shows the chosen nation")
	_expect(_shows(page, "Treaties", true) and _shows(page, "War", false),
		"the chosen tab stays after the redraw")
	_expect(_has_line(page, "Order accepted.", true), "the order's answer is still on screen")
	await _tap(_find_button(page, "Improve relations"))
	_expect(sent == [{"kind": "diplomacy", "action": "improveDo", "target": "BBB"},
		{"kind": "diplomacy", "action": "improveDo", "target": "BBB"}],
		"both taps of the redrawn page name the chosen nation")
	page.exec_command = Callable()
	page.set_campaign_view(_two_nations(5.0, 1.0, [], []))
	_expect(page.find_child("EndAlliance_AAA", true, false) == null, "with no ally there is no button")
	page.set_campaign_view(_two_nations(5.0, 1.0, ["AAA"], []))
	var off := page.find_child("EndAlliance_AAA", true, false) as Button
	_expect(off != null and off.disabled and off.tooltip_text == "Campaign orders are unavailable.",
		"without orders the end-alliance button is disabled and says why")
	page.free()


## The sheet laid out in the window the way the side panel has it, so a finger can reach its buttons.
func _mounted(view: Dictionary, command: Callable) -> Control:
	root.size = Vector2i(915, 412)
	root.content_scale_size = Vector2i(915, 412)
	var page := DIPLOMACY_SHEET.new()
	page.size = Vector2(340, 396)
	page.exec_command = command
	root.add_child(page)
	page.set_campaign_view(view)
	await _wait(3)
	return page


## A finger presses and lifts on the middle of the button, as on a phone (nation_summary_test's _tap).
func _tap(button: Button) -> void:
	_expect(button != null, "button to tap exists")
	if button == null:
		return
	var at := button.get_global_rect().get_center()
	for down: bool in [true, false]:
		var touch := InputEventScreenTouch.new()
		touch.pressed = down
		touch.position = at
		Input.parse_input_event(touch)
		await _wait(2)
	await _wait(4)


func _wait(frames: int) -> void:
	for index in frames:
		await process_frame


func _shows(page: Control, body: String, want: bool) -> bool:
	var found := page.find_child(body, true, false) as Control
	return found != null and found.is_visible_in_tree() == want


func _has_line(page: Control, value: String, shown: bool = false) -> bool:
	for control: Control in _controls(page):
		if control is Label and (control as Label).text == value and (not shown or control.is_visible_in_tree()):
			return true
	return false


func _find_button(page: Control, text: String, enabled: bool = true) -> Button:
	for control: Control in _controls(page):
		if control is Button and (control as Button).text == text and (control as Button).disabled != enabled:
			return control as Button
	return null


func _controls(page: Control) -> Array[Control]:
	var out: Array[Control] = []
	var stack: Array[Node] = [page]
	while not stack.is_empty():
		var node: Node = stack.pop_back()
		if node is Control:
			out.append(node)
		stack.append_array(node.get_children())
	return out


func _expect(condition: bool, label: String) -> void:
	if not condition:
		failures.append(label)
