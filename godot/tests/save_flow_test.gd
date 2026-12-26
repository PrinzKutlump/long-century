extends SceneTree

## PLAY6b (#2087): Continue on the title screen shows only when a readable save exists,
## and Continue restores the saved month and nation.
## C11: under a real finger, opening a second nation leaves the first campaign's autosaves alone, and a
## damaged save with a good spare still offers Continue.

const TITLE = preload("res://ui/title.tscn")
const SHELL = preload("res://ui/shell.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
const SaveMenuScript = preload("res://ui/save_menu.gd")
const OTT_TAG := "OTT"
const SWI_TAG := "SWI"
var failures: Array[String] = []


func _initialize() -> void:
	create_timer(120.0).timeout.connect(func() -> void:
		push_error("save_flow: timed out")
		quit(1))
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	var host := root.get_node_or_null("CampaignHost")
	if host == null:
		_fail("campaign host was not started")
		_finish()
		return
	_clean(host)

	var empty := await _title_continue()
	_expect(empty.get("found", false) and not empty.get("visible", true), "Continue visible with no save")

	host.call("StartNewGame", 7, OTT_TAG)
	var saved: Dictionary = host.call("SaveGame", "slot_1", "Ottoman test")
	_expect(bool(saved.get("ok", false)), "SaveGame failed: " + str(saved.get("why", "")))
	var month_at_save := int(host.call("GetCampaignView").get("month", -1))

	var shown := await _title_continue()
	_expect(shown.get("found", false) and shown.get("visible", false), "Continue hidden after a save")
	var text := str(shown.get("text", ""))
	_expect(text.contains("Ottoman") and text.contains("1836"), "Continue text lacks nation and year: " + text)

	host.call("ClockResume")
	for i in range(200):
		host.call("ClockStep", 60.0)
	_expect(int(host.call("GetCampaignView").get("month", -1)) != month_at_save,
		"clock did not advance, so the restore check proves nothing")

	var loaded: Dictionary = host.call("LoadGame", "slot_1")
	_expect(bool(loaded.get("ok", false)), "LoadGame failed: " + str(loaded.get("why", "")))
	_expect(int(host.call("GetCampaignView").get("month", -1)) == month_at_save,
		"Continue did not restore the saved month")

	await _check_side_menu(host)
	await _check_second_nation(host)
	await _check_damaged_save(host)
	await _check_row_buttons(host)

	_clean(host)
	_finish()


## Play Britain 30 months, open Belgium, go back to the menu: Britain is still there.
func _check_second_nation(host: Node) -> void:
	_clean(host)
	Input.set_emulate_touch_from_mouse(true)  # without it a headless run reports no touchscreen
	root.size = Vector2i(915, 412)
	change_scene_to_packed(TITLE)
	await scene_changed
	await _frames(3)
	await _new_game("GBR")
	_play(host, 30)
	await _main_menu()
	var britain := _rows(host)
	_expect(britain.size() == 3, "Britain should have three autosaves, has %d" % britain.size())

	await _new_game("BEL")
	await _main_menu()
	_expect(_rows(host) == britain, "opening Belgium without playing changed the saves: " + str(_rows(host)))

	await _new_game("BEL")
	_play(host, 14)
	await _main_menu()
	var all := _rows(host)
	_expect(all.size() > britain.size(), "Belgium wrote no autosave of its own")
	for row: Dictionary in britain:
		_expect(all.has(row), "playing Belgium removed a Britain autosave: " + str(row))

	await _tap(current_scene.find_child("Load", true, false))
	var slot: String = britain[0]["slot"]
	var button := current_scene.find_child("Load_" + slot, true, false) as Button
	_expect(button != null and button.text.contains(tr("UI_LOAD_AUTO")), "Britain is not listed as an autosave")
	if button == null:
		return
	(button.get_parent().get_parent() as ScrollContainer).ensure_control_visible(button)
	await _tap(button)
	await _frames(10)
	var view: Dictionary = host.call("GetCampaignView")
	_expect(str(view.get("country", "")) == "GBR" and int(view.get("month", -1)) == 30,
		"the Britain autosave did not load: %s %s" % [view.get("country"), view.get("month")])

	# Nothing has changed since loading, so leaving again must not use up an autosave.
	var before := _rows(host)
	await _main_menu()
	_expect(_rows(host) == before, "leaving an unchanged campaign wrote an autosave")


func _check_damaged_save(host: Node) -> void:
	_clean(host)
	host.call("StartNewGame", 7, OTT_TAG)
	_play(host, 2)
	host.call("SaveGame", "slot_1", "older")
	host.call("SaveGame", "slot_1", "newer")
	host.call("ListSaves")  # the write runs in the background: let it land before the file is damaged
	_damage("user://saves/slot_1.lcsave")
	change_scene_to_packed(TITLE)
	await scene_changed
	await _frames(3)
	var cont := current_scene.find_child("Continue", true, false) as Button
	_expect(cont != null and cont.visible and cont.text.contains("Ottoman"),
		"no Continue for a damaged save with a good spare")
	if cont == null or not cont.visible:
		return
	await _tap(cont)
	await _frames(10)
	_expect(current_scene.scene_file_path == "res://ui/shell.tscn" and int(host.call("GetCampaignView").get("month", -1)) == 2,
		"Continue did not load the spare")


## O8b (#2190): the listing reads only headers, so a row must still load its own save and not the
## newest, a damaged save with no spare keeps a disabled button, and Continue offers the next good one.
func _check_row_buttons(host: Node) -> void:
	_clean(host)
	host.call("StartNewGame", 7, OTT_TAG)
	_play(host, 2)
	host.call("SaveGame", "slot_1", "Ottoman older")
	host.call("StartNewGame", 7, SWI_TAG)
	host.call("SaveGame", "slot_2", "Swiss newer")
	host.call("SaveGame", "slot_3", "Swiss newest")
	host.call("ListSaves")  # let the background write land before the file is damaged
	_damage("user://saves/slot_3.lcsave")  # a good header, damaged contents and no spare
	change_scene_to_packed(TITLE)
	await scene_changed
	await _frames(3)
	var cont := current_scene.find_child("Continue", true, false) as Button
	_expect(cont != null and cont.visible and cont.text.contains("Switzerland"),
		"Continue did not skip the damaged save for the next good one")
	await _tap(current_scene.find_child("Load", true, false))
	var broken := current_scene.find_child("Load_slot_3", true, false) as Button
	_expect(broken != null and broken.disabled, "the damaged save's button is not disabled")
	var button := current_scene.find_child("Load_slot_1", true, false) as Button
	_expect(button != null, "no Load_slot_1 button")
	if button == null:
		return
	(button.get_parent().get_parent() as ScrollContainer).ensure_control_visible(button)
	await _tap(button)
	await _frames(10)
	var view: Dictionary = host.call("GetCampaignView")
	_expect(current_scene.scene_file_path == "res://ui/shell.tscn" and str(view.get("country", "")) == OTT_TAG,
		"Load_slot_1 did not load its own save: %s" % [view.get("country", "")])


func _new_game(tag: String) -> void:
	await _tap(current_scene.find_child("NewGame", true, false))
	var row := current_scene.find_child("Row_" + tag, true, false) as Control
	_expect(row != null, "no flag for " + tag)
	if row == null:
		return
	(current_scene.find_child("Scroll", true, false) as ScrollContainer).ensure_control_visible(row)
	await _tap(row)
	await _tap(current_scene.find_child("Start", true, false))
	await _frames(10)
	var skip := current_scene.find_child("Skip", true, false) as Button
	if skip != null and skip.is_visible_in_tree():
		await _tap(skip)


func _main_menu() -> void:
	await _tap(current_scene.get_node("TopRight/Menu"))
	var found: Button = null
	for button: Button in current_scene.sheet_host.find_children("*", "Button", true, false):
		if button.text == tr("UI_MAIN_MENU"):
			found = button
	_expect(found != null, "no Main menu button")
	if found == null:
		return
	var parent := found.get_parent()
	while parent != null and not parent is ScrollContainer:
		parent = parent.get_parent()
	if parent != null:
		(parent as ScrollContainer).ensure_control_visible(found)
	await _tap(found)
	await _frames(10)
	_expect(current_scene.scene_file_path == "res://ui/title.tscn", "Main menu did not reach the title")


## Runs months, answering any card with its first option.
func _play(host: Node, months: int) -> void:
	host.call("ClockSetSpeed", 1)
	var done := 0
	var guard := 0
	while done < months and guard < months * 20 + 40:
		guard += 1
		host.call("ClockResume")
		var step: Dictionary = host.call("ClockStep", 4.0)
		if bool(step.get("advanced", false)):
			done += 1
		if bool(step.get("card", false)):
			var options: Array = step.get("view", {}).get("decision", {}).get("opts", [])
			if not options.is_empty():
				host.call("ChooseCard", str(options[0].get("k", "")))
	host.call("ClockPause")
	_expect(done == months, "advanced %d of %d months" % [done, months])


## Every listed save, without the "current" mark, which follows the campaign in memory.
func _rows(host: Node) -> Array:
	var rows := Array(host.call("ListSaves"))
	for row: Dictionary in rows:
		row.erase("current")
	return rows


func _clean(host: Node) -> void:
	for row: Dictionary in host.call("ListSaves"):
		host.call("DeleteSave", row["slot"])


func _damage(path: String) -> void:
	var bytes := FileAccess.get_file_as_bytes(path)
	var file := FileAccess.open(path, FileAccess.WRITE)
	file.store_buffer(bytes.slice(0, bytes.size() / 2))
	file.close()


func _frames(count: int) -> void:
	for i in count:
		await process_frame


func _tap(control: Control) -> void:
	_expect(control != null, "no control to tap")
	if control == null:
		return
	await _frames(12)  # let a sliding panel come to rest
	var at := control.get_global_rect().get_center()
	for down: bool in [true, false]:
		var event := InputEventScreenTouch.new()
		event.position = at if down else at + Vector2(3, 2)  # a real finger moves a little
		event.pressed = down
		Input.parse_input_event(event)
		await _frames(2)
	await _frames(4)


## Side menu: Save opens the slot page, Delete needs two presses, and back closes the sheet
## before it opens the menu again.
func _check_side_menu(host: Node) -> void:
	host.call("SaveGame", "slot_2", "Delete me")
	var shell := SHELL.instantiate()
	root.add_child(shell)
	await process_frame
	await process_frame
	shell._toggle_campaign_menu()
	_expect(shell.get_node("Sheet").visible, "side menu did not open")
	shell._menu.open_save_menu()
	_expect(shell._campaign_page is SaveMenuScript, "Save did not open the save page")
	_expect(shell.get_node("Sheet").visible, "save page did not open the sheet")
	_expect(not bool(shell._menu._confirm_action("delete", "slot_2")), "Delete ran on one press")
	_expect(bool(shell._menu._confirm_action("delete", "slot_2")), "Delete did not run on the second press")
	shell._menu.on_back_requested()
	_expect(not shell.get_node("Sheet").visible, "back did not close the open sheet first")
	shell._menu.on_back_requested()
	_expect(shell.get_node("Sheet").visible, "back did not open the side menu")
	shell.queue_free()
	await process_frame


## Adds a title screen to the root, waits two frames and returns its Continue button.
func _title_continue() -> Dictionary:
	var title := TITLE.instantiate()
	root.add_child(title)
	await process_frame
	await process_frame
	var button := title.find_child("Continue", true, false) as Button
	var info := {"found": button != null}
	if button != null:
		info["visible"] = button.visible
		info["text"] = button.text
	else:
		_fail("Continue button missing from title")
	title.queue_free()
	await process_frame
	return info


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)


func _fail(reason: String) -> void:
	failures.append(reason)


func _finish() -> void:
	for failure in failures:
		push_error(failure)
	print("save_flow: %s" % ("ok" if failures.is_empty() else "FAILED"))
	quit(0 if failures.is_empty() else 1)
