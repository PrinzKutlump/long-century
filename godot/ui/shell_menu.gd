extends RefCounted

## PLAY6b (#2087): the side menu's Save, Settings and Main menu entries, and the Android
## back button (closes the open sheet first, then opens the side menu; never quits).
## The shell owns this object and passes itself in.

const SAVE_MENU = preload("res://ui/save_menu.gd")
const SETTINGS_SCENE = preload("res://ui/settings.tscn")
const TITLE_SCENE := "res://ui/title.tscn"
const ANDROID_LIFECYCLE = preload("res://app/android_lifecycle.gd")

var shell: Control
var _lifecycle: Node
var _settings_page: Control
## A load or delete waits for a second press on the same slot.
var _pending_action := {}
## The file behind the page's Autosave row.
var _autosave_slot := "autosave"


func _init(owner_shell: Control) -> void:
	shell = owner_shell


func menu_button(key: String, action: Callable) -> Button:
	var button := Button.new()
	button.text = tr(key)
	button.custom_minimum_size = Vector2(48, 48)
	button.pressed.connect(action)
	return button


func _host() -> Node:
	return shell.get_node_or_null("/root/CampaignHost")


## The Android back button closes the open sheet first, then opens the side menu.
## It never quits; closing the window quits after the host autosaves.
func setup_lifecycle() -> void:
	shell.get_tree().set_auto_accept_quit(false)
	shell.get_tree().quit_on_go_back = false
	_lifecycle = ANDROID_LIFECYCLE.new()
	shell.add_child(_lifecycle)
	_lifecycle.back_requested.connect(on_back_requested)
	# A phone call or a switch to another app stops time until the player starts it again.
	_lifecycle.app_paused.connect(func() -> void:
		if is_instance_valid(shell._speed_bar):
			shell._speed_bar.stop())


func on_back_requested() -> void:
	if is_instance_valid(_settings_page):
		_close_settings_page()
	elif is_instance_valid(shell._ending_page) and shell._ending_page.is_open():
		shell._ending_page.close()
	elif is_instance_valid(shell._event_card) and shell._event_card.visible:
		shell._event_card.hide()
		shell._on_decision_set_aside()
	elif shell.get_node("Sheet").visible:
		shell.set_sheet_open(false)
	else:
		shell._toggle_campaign_menu()


func open_save_menu() -> void:
	shell._clear_campaign_page()
	var menu := SaveMenu.new()
	shell._campaign_page = menu
	shell.sheet_host.add_child(menu)
	shell.get_node("Sheet").reset(tr("UI_SAVE"))
	menu.save_requested.connect(_on_save_requested)
	menu.load_requested.connect(_on_load_requested)
	menu.delete_requested.connect(_on_delete_requested)
	menu.autosave_requested.connect(_on_autosave_requested)
	_refresh_save_menu()
	shell.set_sheet_open(true)


func _refresh_save_menu() -> void:
	var host := _host()
	if host == null or not (shell._campaign_page is SaveMenu):
		return
	(shell._campaign_page as SaveMenu).refresh_slots(_menu_rows(host.call("ListSaves")))


## The page has one Autosave row: the newest autosave of the campaign being played.
func _menu_rows(saves: Array) -> Array:
	var rows: Array = []
	var shown := false
	for row: Dictionary in saves:  # newest first
		if not bool(row.get("auto", false)):
			rows.append(row)
		elif not shown and bool(row.get("current", false)):
			shown = true
			_autosave_slot = str(row.get("slot", ""))
			var newest := row.duplicate()
			newest["slot"] = "autosave"
			rows.append(newest)
	return rows


func _menu_status(text: String) -> void:
	if shell._campaign_page is SaveMenu:
		(shell._campaign_page as SaveMenu).set_status(text)


func _on_save_requested(slot: String, label: String) -> void:
	_run_save(slot, label)


func _on_autosave_requested() -> void:
	_run_save("autosave", "Autosave")


func _run_save(slot: String, label: String) -> bool:
	var host := _host()
	if host == null:
		return false
	var result: Dictionary = host.call("SaveGame", slot, label)
	var ok := bool(result.get("ok", false))
	_menu_status(tr("UI_SAVE_DONE") if ok else tr("UI_SAVE_FAILED") + " " + str(result.get("why", "")))
	_refresh_save_menu()
	return ok


func _on_load_requested(slot: String) -> void:
	if not _confirm_action("load", slot):
		return
	var host := _host()
	if host == null:
		return
	var result: Dictionary = host.call("LoadGame", _autosave_slot if slot == "autosave" else slot)
	if not bool(result.get("ok", false)):
		_menu_status(str(result.get("why", "")))
		return
	shell.get_tree().reload_current_scene()


func _on_delete_requested(slot: String) -> void:
	if not _confirm_action("delete", slot):
		return
	var host := _host()
	if host == null:
		return
	host.call("DeleteSave", slot)
	_menu_status(tr("UI_SAVE_DELETED"))
	_refresh_save_menu()


func _confirm_action(action: String, slot: String) -> bool:
	var key := action + ":" + slot
	if _pending_action.get("key", "") == key:
		_pending_action = {}
		return true
	_pending_action = {"key": key}
	_menu_status(tr("UI_SAVE_CONFIRM_" + action.to_upper()))
	return false


## Autosaves, then returns to the title. Continue there loads the newest save.
func go_main_menu() -> void:
	var host := _host()
	if host != null:
		host.call("Autosave")
	shell.set_sheet_open(false)
	shell.get_tree().change_scene_to_file(TITLE_SCENE)


func open_settings_page() -> void:
	if is_instance_valid(_settings_page):
		return
	_settings_page = SETTINGS_SCENE.instantiate()
	_settings_page.connect("closed", _close_settings_page)
	shell.add_child(_settings_page)
	_settings_page.call("configure", Callable(), OS.is_debug_build())


func _close_settings_page() -> void:
	if is_instance_valid(_settings_page):
		_settings_page.queue_free()
	_settings_page = null
	shell.call("apply_settings")
