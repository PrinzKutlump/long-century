extends SceneTree

const SHELL = preload("res://ui/shell.tscn")
const SHEET = preload("res://ui/province_sheet.gd")
const FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"

var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var fixture: Variant = JSON.parse_string(FileAccess.get_file_as_string(FIXTURE))
	if not fixture is Dictionary:
		push_error("Campaign view fixture could not be read")
		quit(1)
		return
	var before := JSON.stringify(fixture)
	_expect((fixture["provinces"] as Array).size() == 184, "fixture has the 184 provinces")
	await _check(Vector2i(915, 412), 1.0, fixture, true)
	await _check(Vector2i(915, 412), 1.25, fixture, false)
	await _check(Vector2i(640, 360), 1.0, fixture, false)
	await _check(Vector2i(640, 360), 1.25, fixture, false)
	await _check_touch(fixture)
	_expect(JSON.stringify(fixture) == before, "fixture changed by the sheet")
	for failure in failures:
		push_error(failure)
	print("Province sheet: %d failures" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check(target: Vector2i, text_scale: float, fixture: Dictionary, full: bool) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var shell = SHELL.instantiate()
	shell.map_scene = null
	shell.theme = shell.theme.duplicate()
	shell.theme.default_font_size = roundi(shell.theme.default_font_size * text_scale)
	viewport.add_child(shell)
	shell.set_sheet_open(true)
	var sheet = SHEET.new()
	shell.sheet_host.add_child(sheet)
	_expect(sheet.show_province(fixture, "LON"), "LON is in the view")
	await process_frame
	var build_button := sheet.get_node("BuildHere") as Button
	_expect(not build_button.visible, "Build here hidden on foreign LON")
	_expect(sheet.show_province(fixture, "ZUR") and build_button.visible, "Build here moved to own ZUR")
	_expect(sheet.show_province(fixture, "LON") and not build_button.visible, "Build here hidden again on LON")
	await process_frame
	var panel: Control = shell.get_node("Sheet") as Control
	var context := "%s at %d%% text" % [target, roundi(text_scale * 100)]
	_expect(panel.get_global_rect().end.x <= target.x + 0.5, context + ": sheet panel overflows")
	for node: Node in sheet.find_children("*", "Button", true, false):
		var button := node as Button
		if not button.is_visible_in_tree():
			continue
		_expect(button.size.y >= 44.0 and button.size.x >= 44.0, context + ": " + button.name + " under 44 px")
		_expect(button.get_global_rect().end.x <= panel.get_global_rect().end.x + 0.5, context + ": " + button.name + " overflows")
	for node: Node in sheet.find_children("*", "Label", true, false):
		var label := node as Label
		if label.is_visible_in_tree():
			_expect(label.get_global_rect().end.x <= panel.get_global_rect().end.x + 1.0, context + ": " + label.name + " overflows")
	if full:
		_expect((sheet.get_node("Name") as Label).text == "London & the South", "name")
		_expect((sheet.get_node("Meta") as Label).text == "GBR · coastal", "header")
		var shown := {
			"Stats/Farms": "Farms: Grain", "Stats/Mines": "Mines: none",
			"Stats/Railway": "Railway: 4", "Stats/Fort": "Fort: 2",
		}
		for path: String in shown:
			_expect((sheet.get_node(path) as Label).text == shown[path], path)
		_expect((sheet.get_node("Stats/StatPeople") as Button).text == "People: 18M", "people")
		_expect((sheet.get_node("Stats/StatUnrest") as Button).text == "Unrest: 0", "unrest")
		_expect(sheet.show_province(fixture, "MLY") and "NED colony" in (sheet.get_node("Meta") as Label).text, "colony")
		_expect(not build_button.visible, "Build here hidden on foreign MLY")
		_expect(sheet.show_province(fixture, "GRL") and "Wasteland" in (sheet.get_node("Meta") as Label).text, "wasteland")
		_expect(not build_button.visible, "Build here hidden on wasteland GRL")
		sheet.show_province(fixture, "LON")
		await process_frame
	(sheet.get_node("Stats/StatPeople") as Button).pressed.emit()
	await process_frame
	var tip: Control = sheet.get_node("Stats/Tooltip") as Control
	var rows: VBoxContainer = tip.get_node("Body/Rows") as VBoxContainer
	_expect(tip.visible and rows.get_child_count() == 8, context + ": people breakdown")
	var top: Label = rows.get_child(0) as Label if rows.get_child_count() > 0 else null
	_expect(top != null and top.text == "FAR: 14M", context + ": top group")
	_expect(tip.get_global_rect().end.x <= panel.get_global_rect().end.x + 0.5, context + ": breakdown overflows")
	if full:
		(sheet.get_node("Stats/StatUnrest") as Button).pressed.emit()
		await process_frame
		_expect((rows.get_child(0) as Label).text == "Controller: GBR", "controller row")
		_expect((rows.get_child(1) as Label).text == "Occupation: 0", "occupation row")
	viewport.queue_free()


func _check_touch(fixture: Dictionary) -> void:
	root.size = Vector2i(915, 412)
	root.content_scale_size = Vector2i(915, 412)
	var shell = SHELL.instantiate()
	shell.map_scene = null
	root.add_child(shell)
	await _wait(3)
	shell.set_sheet_open(true)
	var sheet = SHEET.new()
	shell.sheet_host.add_child(sheet)
	var tapped: Array[String] = []
	sheet.build_requested.connect(func(province: String): tapped.append(province))
	_expect(sheet.show_province(fixture, "ZUR"), "ZUR is in the view")
	await _wait(2)
	var button := sheet.get_node("BuildHere") as Button
	_expect(button.visible, "Build here shown on own ZUR")
	var scroll := shell.get_node("Sheet/Body/Scroll") as Control
	scroll.ensure_control_visible(button)
	await _wait(4)
	await _tap(button)
	_expect(tapped == ["ZUR"], "real tap sends build request once for ZUR: %s" % [tapped])
	shell.queue_free()
	await _wait(2)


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


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
