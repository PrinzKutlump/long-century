extends SceneTree
## Nation summary, "Needs you now": warnings come from real CampaignView conditions, most urgent first,
## and each gold button, tapped with a real finger, opens the page where it is dealt with.

const SHELL = preload("res://ui/shell.tscn")
const FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"
var _failures := 0
var _shell: Control
var _base: Dictionary = {}


func _initialize() -> void:
	create_timer(90.0).timeout.connect(func():
		push_error("Nation summary test timed out")
		quit(1))
	call_deferred("_run")


func _run() -> void:
	var parsed: Variant = JSON.parse_string(FileAccess.get_file_as_string(FIXTURE))
	if not parsed is Dictionary:
		push_error("Missing CampaignView fixture")
		quit(1)
		return
	_base = parsed
	root.size = Vector2i(915, 412)
	root.content_scale_size = Vector2i(915, 412)
	_shell = SHELL.instantiate()
	_shell.map_scene = null
	root.add_child(_shell)
	await _wait(3)

	await _check_calm()
	await _check_order()
	await _check_other()
	await _check_taps()
	print("Nation summary: %d failures" % _failures)
	quit(0 if _failures == 0 else 1)


## A quiet nation: money coming in, no war, no movement, a tech under study.
func _quiet() -> Dictionary:
	var view := _base.duplicate(true)
	view["decision"] = null
	view["nation"]["war"] = []
	view["nation"]["res"] = "something"
	view["nation"]["stat"]["net"] = 100.0
	view["politics"]["movements"] = []
	view["units"] = []
	return view


func _crowded() -> Dictionary:
	var view := _quiet()
	var me := str(view["country"])
	view["nation"]["war"] = ["w1"]
	view["world"]["wars"] = [{"id": "w1", "att": ["FRA"], "def": [me], "ws": 0.0}]
	view["units"] = [
		{"owner": "FRA", "loc": "PAR", "count": 21, "naval": false, "rebel": false},
		{"owner": me, "loc": "X", "count": 5, "naval": false, "rebel": false},
	]
	view["treasury"] = 250.0
	view["nation"]["stat"]["net"] = -100.0
	view["nation"]["res"] = null
	view["nation"]["resQ"] = []
	return view


func _check_calm() -> void:
	await _show(_quiet())
	var page := _page()
	_expect(page.find_child("Calm", true, false) != null, "A quiet nation says nothing needs attention")
	_expect(page.find_child("Need0", true, false) == null, "No warning cards when quiet")
	for tile in ["Treasury", "People", "Debt"]:
		_expect(page.find_child(tile, true, false) != null, "Headline tile " + tile)


func _check_order() -> void:
	var view := _crowded()
	view["decision"] = {"title": "Greece asks for talks", "txt": "", "opts": [{"k": "a", "label": "Talk", "txt": ""}]}
	await _show(view)
	_expect(_titles() == ["A decision is waiting", "Money runs out in 2 months", "At war with %s" % _enemy_name(view)],
		"Decision, then money nearly gone, then war; only three: %s" % [_titles()])
	var detail := _page().find_child("Need2", true, false).find_child("NeedDetail", true, false) as Label
	_expect(detail.text == "Their brigades: 21, yours: 5", "War counts both armies")

	view["decision"] = null
	var mine: Dictionary = view["provinces"].filter(func(p): return p["owner"] == view["country"])[0]
	mine["controller"] = "FRA"
	await _show(view)
	_expect(_titles()[0].ends_with("holds our land"), "Occupied land comes first: %s" % [_titles()])
	mine["controller"] = "REB"
	view["nation"]["war"] = []
	view["treasury"] = 1000000.0
	view["politics"]["movements"] = [{"key": "N:arab", "n": 100000.0, "pv": {mine["id"]: 5.0}}]
	await _show(view)
	_expect(_titles() == ["Rebels have risen", "Revolt brewing", "Nothing is being researched"], "Rebels, brewing revolt, research: %s" % [_titles()])
	var tiles := _page().find_child("Headline", true, false) as Control
	var shown := (_shell.get_node("Sheet/Body/Scroll") as Control).get_global_rect()
	_expect(tiles.get_global_rect().end.y <= shown.end.y, "Three warnings and the tiles fit without scrolling")


func _check_other() -> void:
	var view := _quiet()
	var me := str(view["country"])
	view["world"]["coalitions"] = {me: {"mem": ["FRA", "RUS"]}}
	view["nation"]["blk"] = {"share": 0.5}
	view["nation"]["we"] = 60.0
	await _show(view)
	_expect(_titles() == ["A coalition is against us", "Our ports are blockaded", "The people are weary of war"],
		"Coalition, blockade, weariness: %s" % [_titles()])
	await _tap(_go(0))
	_expect(_page().get_script().resource_path.ends_with("diplomacy_sheet.gd"), "World opens diplomacy")
	view = _quiet()
	view["nation"]["infamy"] = 20.0
	await _show(view)
	_expect(_titles() == ["Our neighbours are alarmed"], "Infamy close to a coalition: %s" % [_titles()])
	view = _quiet()
	view["nation"]["debt"] = 1.0e12
	await _show(view)
	_expect(_titles() == ["Lenders are losing patience"], "Debt near the limit: %s" % [_titles()])


func _check_taps() -> void:
	var view := _crowded()
	view["decision"] = {"title": "Greece asks for talks", "txt": "", "opts": [{"k": "a", "label": "Talk", "txt": ""}]}
	await _show(view)
	await _tap(_go(0))
	var card: Variant = _shell.get("_event_card")
	_expect(card != null and (card as Control).visible, "Answer opens the decision")
	if card != null:
		(card as Control).hide()

	await _show(view)
	await _tap(_go(1))
	_expect(_page().find_child("Spending_edu", true, false) != null, "Spending opens the Spending tab")

	view["decision"] = null
	view["treasury"] = 1000000.0
	await _show(view)
	await _tap(_go(0))
	_expect(_page().get_script().resource_path.ends_with("military_sheet.gd"), "Army opens the Army page")

	await _show(_with_movement())
	await _tap(_go(0))
	_expect(_page().get_script().resource_path.ends_with("politics_sheet.gd"), "Reform opens the laws page")

	var idle := _quiet()
	idle["nation"]["res"] = null
	idle["nation"]["resQ"] = []
	await _show(idle)
	await _tap(_go(0))
	_expect(_page().get_script().resource_path.ends_with("research_sheet.gd"), "Research opens the research page")


func _with_movement() -> Dictionary:
	var view := _quiet()
	var mine: Dictionary = view["provinces"].filter(func(p): return p["owner"] == view["country"])[0]
	view["politics"]["movements"] = [{"key": "I:lib", "n": 100000.0, "pv": {mine["id"]: 5.0}}]
	return view


func _enemy_name(view: Dictionary) -> String:
	return str(view.get("nationNames", {}).get("FRA", _ledger_name(view, "FRA")))


func _ledger_name(view: Dictionary, tag: String) -> String:
	for row: Variant in view.get("ledger", []):
		if str(row.get("tag", "")) == tag:
			return str(row.get("name", tag))
	return tag


func _show(view: Dictionary) -> void:
	_shell.set_campaign_view(view)
	var card: Variant = _shell.get("_event_card")
	if card != null:
		(card as Control).hide()
	_shell.open_campaign_page("nat")
	await _wait(4)


func _page() -> Control:
	return _shell.sheet_host.get_child(_shell.sheet_host.get_child_count() - 1)


func _go(index: int) -> Control:
	return _page().find_child("Go%d" % index, true, false) as Control


func _titles() -> Array:
	var out: Array = []
	for index in 4:
		var card := _page().find_child("Need%d" % index, true, false)
		if card != null:
			out.append((card.find_child("NeedTitle", true, false) as Label).text)
	return out


## A finger goes down, moves a few points and lifts, as on a phone.
func _tap(button: Control) -> void:
	_expect(button != null, "Button to tap exists")
	if button == null:
		return
	var at := button.get_global_rect().get_center()
	var down := InputEventScreenTouch.new()
	down.position = at
	down.pressed = true
	Input.parse_input_event(down)
	await _wait(2)
	var drag := InputEventScreenDrag.new()
	drag.position = at + Vector2(3, 2)
	drag.relative = Vector2(3, 2)
	Input.parse_input_event(drag)
	await _wait(2)
	var up := InputEventScreenTouch.new()
	up.position = at + Vector2(3, 2)
	up.pressed = false
	Input.parse_input_event(up)
	await _wait(4)


func _wait(frames: int) -> void:
	for index in frames:
		await process_frame


func _expect(ok: bool, what: String) -> void:
	if not ok:
		_failures += 1
		push_error("FAIL: " + what)
