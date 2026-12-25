extends Control

## Title page (B610, round 9 choice B): name and buttons at the left, soldiers on parade at the right.

const SHELL_SCENE := "res://ui/shell.tscn"
const SETTINGS_SCENE = preload("res://ui/settings.tscn")
const NATION_PICKER = preload("res://ui/nation_picker.gd")
const ENGLISH = preload("res://ui/strings.en.translation")
const THEME = preload("res://ui/kit/theme.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const T = preload("res://ui/kit/tokens.gd")
const ART = preload("res://ui/title_art.gd")
const SAVES = preload("res://ui/title_saves.gd")
const SettingsStore = preload("res://ui/settings_store.gd")
const COLUMN_W := 270.0
const BUTTON_H := 48.0
const TIP_KEYS := [
	"TIP_01", "TIP_02", "TIP_03", "TIP_04", "TIP_05", "TIP_06",
	"TIP_07", "TIP_08", "TIP_09", "TIP_10", "TIP_11", "TIP_12",
]

var _settings: Node
var _picker: Control
var _saves: Control
var _column: Control
var _exec_command: Callable


## The campaign host supplies the adapter that stamps and applies orders.
func configure(command: Callable) -> void:
	_exec_command = command
	if is_instance_valid(_settings):
		_configure_settings()


## The Android back button closes settings, the nation picker or the saves first; from the title it quits.
func _notification(what: int) -> void:
	if what != NOTIFICATION_WM_GO_BACK_REQUEST:
		return
	if is_instance_valid(_settings):
		_close_settings()
	elif is_instance_valid(_picker):
		_close_picker()
	elif is_instance_valid(_saves):
		_close_saves()
	else:
		get_tree().quit()


func _ready() -> void:
	get_tree().quit_on_go_back = false
	TranslationServer.add_translation(ENGLISH)
	SettingsStore.load_and_apply()
	add_child(ART.new())
	_column = Control.new()
	_column.name = "Column"
	_column.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_column.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(_column)
	var heading := _label("Heading", "UI_TITLE", "Title")
	heading.add_theme_constant_override("line_spacing", -16)
	heading.add_theme_color_override("font_shadow_color", Color.BLACK)
	heading.add_theme_constant_override("shadow_offset_y", 3)
	_column.add_child(heading)
	var cont := _continue_button()
	_column.add_child(cont)
	_column.add_child(_button("NewGame", "UI_NEW_GAME", _start_game, "" if cont.visible else "Primary"))
	_column.add_child(_button("Load", "UI_LOAD_GAME", _open_saves))
	_column.add_child(_button("Settings", "UI_SETTINGS", _open_settings))
	var tip := _label("Tip", _pick_tip_key(), "Muted")
	_column.add_child(tip)
	resized.connect(_layout)
	_apply_settings()


## O9: the saved text size on the whole title, then a fresh layout for it.
func _apply_settings() -> void:
	theme = THEME.build(SettingsStore.font_size(T.SIZE_BODY))
	_layout()


## The left column: the name, the buttons that are shown, then the history tip.
func _layout() -> void:
	var short := size.y < 400.0
	var left := clampf(size.x * 0.06, 16.0, 56.0)
	var heading := _column.get_node("Heading") as Label
	heading.add_theme_font_size_override("font_size", 36 if short else 44)
	heading.position = Vector2(left, 14 if short else 30)
	heading.size = Vector2(COLUMN_W, 0)
	var top := 100.0 if short else 148.0
	for node_name: String in ["Continue", "NewGame", "Load", "Settings"]:
		var button := _column.get_node(node_name) as Button
		if not button.visible:
			continue
		button.position = Vector2(left, top)
		button.size = Vector2(COLUMN_W, BUTTON_H)
		top += BUTTON_H + (4.0 if short else 7.0)
	var tip := _column.get_node("Tip") as Label
	tip.add_theme_font_size_override("font_size", SettingsStore.font_size(11 if short else 12))
	tip.position = Vector2(left, top + 2.0)
	var room := Vector2(minf(300.0 if short else 360.0, size.x - left - 8.0), 0)
	tip.custom_minimum_size = room
	tip.size = room
	tip.set_deferred("size", room)  # its height follows the width one frame later


func _label(node_name: String, key: String, variation: String) -> Label:
	var label := PARTS.label(tr(key), variation, node_name)
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.custom_minimum_size = Vector2(COLUMN_W, 0)
	return label


func _pick_tip_key() -> String:
	var rng := RandomNumberGenerator.new()
	rng.seed = Time.get_ticks_usec()
	return TIP_KEYS[rng.randi_range(0, TIP_KEYS.size() - 1)]


func _button(node_name: String, key: String, action: Callable, variant := "") -> Button:
	var button := PARTS.button(tr(key), variant, node_name)
	button.pressed.connect(action)
	return button


## PLAY6b: Continue loads the newest readable save. It stays hidden when there is none.
func _continue_button() -> Button:
	var newest := _newest_save()
	var button := _button("Continue", "UI_CONTINUE", _continue_game.bind(str(newest.get("slot", ""))), "Primary")
	button.clip_text = true
	button.visible = not newest.is_empty()
	if not newest.is_empty():
		button.text = tr("UI_CONTINUE_INFO") % [_nation_name(str(newest.get("player", ""))), int(newest.get("year", 1836))]
	return button


func _newest_save() -> Dictionary:
	var host := get_node_or_null("/root/CampaignHost")
	if host == null:
		return {}
	for row in host.call("ListSaves"):
		if row is Dictionary and not bool(row.get("broken", false)):
			return row
	return {}


func _nation_name(tag: String) -> String:
	var host := get_node_or_null("/root/CampaignHost")
	if host != null:
		for nation: Dictionary in host.call("ListNations"):
			if str(nation.get("tag", "")) == tag:
				return str(nation.get("name", tag))
	return tag


func _open_saves() -> void:
	if is_instance_valid(_saves):
		return
	var host := get_node_or_null("/root/CampaignHost")
	if host == null:
		return
	_saves = SAVES.new()
	_saves.name = "Saves"
	add_child(_saves)
	_saves.load_requested.connect(_continue_game)
	_saves.closed.connect(_close_saves)
	var rows: Array = host.call("ListSaves")
	for row: Dictionary in rows:
		if not bool(row.get("broken", false)):
			row["name"] = _nation_name(str(row.get("player", "")))
	_saves.show_saves(rows)


func _close_saves() -> void:
	if is_instance_valid(_saves):
		_saves.queue_free()
	_saves = null


func _continue_game(slot: String) -> void:
	var host := get_node_or_null("/root/CampaignHost")
	if host == null or slot.is_empty():
		return
	var result: Dictionary = host.call("LoadGame", slot)
	if bool(result.get("ok", false)) and ResourceLoader.exists(SHELL_SCENE):
		get_tree().change_scene_to_file(SHELL_SCENE)


func _start_game() -> void:
	if is_instance_valid(_picker):
		return
	var host := get_node_or_null("/root/CampaignHost")
	if host == null:
		return
	_picker = NATION_PICKER.new()
	_picker.name = "NationPicker"
	add_child(_picker)
	_picker.nation_chosen.connect(_on_nation_chosen)
	_picker.cancelled.connect(_close_picker)
	_picker.show_nations(host.call("ListNations"))


func _on_nation_chosen(tag: String) -> void:
	get_node("/root/CampaignHost").call("StartNewGame", 7, tag)
	if ResourceLoader.exists(SHELL_SCENE):
		get_tree().change_scene_to_file(SHELL_SCENE)


func _close_picker() -> void:
	if is_instance_valid(_picker):
		_picker.queue_free()
	_picker = null


func _open_settings() -> void:
	if is_instance_valid(_settings):
		return
	_settings = SETTINGS_SCENE.instantiate()
	_configure_settings()
	_settings.connect("closed", _close_settings)
	add_child(_settings)


func _configure_settings() -> void:
	var test_build := OS.is_debug_build()
	var command := Callable()
	if test_build and _exec_command.is_valid():
		command = _apply_test_command
	_settings.configure(command, test_build)


func _apply_test_command(order: Dictionary) -> Dictionary:
	if not OS.is_debug_build() or not _exec_command.is_valid():
		return {"ok": false, "cheat": 0}
	var test_order := order.duplicate()
	test_order["testBuild"] = true
	return _exec_command.call(test_order)


func _close_settings() -> void:
	if is_instance_valid(_settings):
		_settings.queue_free()
	_settings = null
	_apply_settings()
