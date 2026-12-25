extends SceneTree

## PLAY1b (#2073): nation picker on New game, filters, layout and start flow.

const TITLE = preload("res://ui/title.tscn")
const PICKER = preload("res://ui/nation_picker.gd")
const RULES = preload("res://ui/nation_rating.gd")
const ENGLISH = preload("res://ui/strings.en.translation")
const OTT_TAG := "OTT"
var failures: Array[String] = []
func _initialize() -> void:
	call_deferred("_run")
func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	var host := root.get_node_or_null("CampaignHost")
	var nations: Array = host.call("ListNations") if host != null else []
	_expect(host != null and not nations.is_empty(), "CampaignHost did not list nations")
	for target: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		await _check_layout(nations, target)
	if host != null:
		await _check_title_flow(host)
	for failure in failures:
		push_error(failure)
	print("nation_picker_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)
func _check_layout(nations: Array, target: Vector2i) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var picker := PICKER.new()
	viewport.add_child(picker)
	picker.call("show_nations", nations)
	await process_frame
	await process_frame
	var bounds := Rect2(Vector2.ZERO, Vector2(target))
	for node_name: String in ["Start", "Back"]:
		var button := picker.find_child(node_name, true, false) as Control
		_expect(button != null and bounds.encloses(button.get_global_rect()) and button.size.y >= 44.0,
			"%s: %s missing, overflow or under 44 px" % [target, node_name])
	var rows := _rows(picker)
	_expect(rows.size() == nations.size(), "%s: %d of %d nations reachable" % [target, rows.size(), nations.size()])
	_expect(not rows.is_empty() and str(rows[0].name) == "Row_" + _first(nations), "%s: not ordered by standing" % target)
	for row: Button in rows:
		_expect(row.size.y >= 48.0, "%s: row %s under 48 px" % [target, row.name])
		_expect(row.find_children("*", "TextureRect", true, false)[0].texture != null, "%s: %s has no flag" % [target, row.name])
	var ott := picker.find_child("Row_" + OTT_TAG, true, false) as Button
	var start := picker.find_child("Start", true, false) as Button
	_expect(ott != null and ott.button_pressed and start != null and not start.disabled, "%s: no nation preselected" % target)
	_check_filters(picker, nations, target)
	viewport.queue_free()
	await process_frame
func _first(nations: Array) -> String:
	for nation: Dictionary in nations:
		if int(nation["rank"]) == 1:
			return str(nation["tag"])
	return ""
func _check_filters(picker: Node, nations: Array, target: Vector2i) -> void:
	var seen := 0
	for item: Array in [["FilterEasy", "easy"], ["FilterMedium", "medium"], ["FilterHard", "hard"], ["FilterAll", ""]]:
		var button := picker.find_child(item[0], true, false) as Button
		_expect(button != null, "%s: missing %s" % [target, item[0]])
		if button == null:
			continue
		button.button_pressed = true
		button.pressed.emit()
		var rows := _rows(picker)
		var count := nations.filter(func(n: Dictionary) -> bool: return item[1] == "" or RULES.difficulty(n) == item[1]).size()
		_expect(count > 0 and rows.size() == count, "%s: %s shows %d of %d" % [target, item[0], rows.size(), count])
		if item[1] != "":
			seen += rows.size()
			_expect(rows.any(func(row: Button) -> bool: return row.button_pressed), "%s: %s selects nothing" % [target, item[0]])
	_expect(seen == nations.size(), "%s: the three levels hold %d of %d nations" % [target, seen, nations.size()])
func _check_title_flow(host: Node) -> void:
	change_scene_to_packed(TITLE)
	await scene_changed
	host.call("StartNewGame", 7)
	var hash_before := str(host.call("GetCoreHash"))
	var new_game := current_scene.find_child("NewGame", true, false) as Button
	_expect(new_game != null, "title has no New game button")
	if new_game == null:
		return
	new_game.pressed.emit()
	await process_frame
	var picker := current_scene.find_child("NationPicker", true, false)
	_expect(picker != null and str(host.call("GetCoreHash")) == hash_before, "New game picker or hash")
	if picker == null:
		return
	var back := picker.find_child("Back", true, false) as Button
	_expect(back != null, "picker has no Back")
	if back != null:
		back.pressed.emit()
		await process_frame
		await process_frame
		_expect(current_scene.find_child("NationPicker", true, false) == null, "Back did not close picker")
	new_game.pressed.emit()
	await process_frame
	picker = current_scene.find_child("NationPicker", true, false)
	if picker == null:
		_expect(false, "New game did not reopen picker")
		return
	var ott := picker.find_child("Row_" + OTT_TAG, true, false) as Button
	var start := picker.find_child("Start", true, false) as Button
	_expect(ott != null and start != null, "picker lacks Ottoman row or Start")
	if ott == null or start == null:
		return
	ott.button_pressed = true
	ott.pressed.emit()
	_expect(not start.disabled and str(host.call("GetCoreHash")) == hash_before, "selection changed campaign")
	start.pressed.emit()
	await scene_changed
	var view: Dictionary = host.call("GetCampaignView")
	_expect(str(view.get("country", "")) == OTT_TAG, "Start did not choose OTT")
	_expect(current_scene != null and current_scene.scene_file_path == "res://ui/shell.tscn", "Start did not open shell")
func _rows(picker: Node) -> Array[Button]:
	var buttons: Array[Button] = []
	var list := picker.find_child("List", true, false)
	if list == null:
		return buttons
	for child in list.get_children():
		if child is Button:
			buttons.append(child)
	return buttons

func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
