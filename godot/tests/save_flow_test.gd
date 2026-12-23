extends SceneTree

## PLAY6b (#2087): Continue on the title screen shows only when a readable save exists,
## and Continue restores the saved month and nation.

const TITLE = preload("res://ui/title.tscn")
const SHELL = preload("res://ui/shell.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
const SaveMenuScript = preload("res://ui/save_menu.gd")
const OTT_TAG := "OTT"
var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	var host := root.get_node_or_null("CampaignHost")
	if host == null:
		_fail("campaign host was not started")
		_finish()
		return
	for slot in ["autosave", "slot_1", "slot_2", "slot_3"]:
		host.call("DeleteSave", slot)

	var empty := await _title_continue()
	_expect(empty.get("found", false) and not empty.get("visible", true), "Continue visible with no save")

	host.call("StartNewGame", 7, OTT_TAG)
	var saved: Dictionary = host.call("SaveGame", "slot_1", "Ottoman test")
	_expect(bool(saved.get("ok", false)), "SaveGame failed: " + str(saved.get("why", "")))
	var month_at_save := int(host.call("GetCampaignView").get("month", -1))

	var shown := await _title_continue()
	_expect(shown.get("found", false) and shown.get("visible", false), "Continue hidden after a save")
	var text := str(shown.get("text", ""))
	_expect(text.contains("Ottoman Empire") and text.contains("1836"), "Continue text lacks nation and year: " + text)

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

	for slot in ["autosave", "slot_1", "slot_2", "slot_3"]:
		host.call("DeleteSave", slot)
	_finish()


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
