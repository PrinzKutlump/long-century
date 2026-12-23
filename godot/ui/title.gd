extends Control

## Port of the JavaScript title page (GD24b). Landscape-safe, string-table text.

const SHELL_SCENE := "res://ui/shell.tscn"
const SETTINGS_SCENE = preload("res://ui/settings.tscn")
const NATION_PICKER = preload("res://ui/nation_picker.gd")
const ENGLISH = preload("res://ui/strings.en.translation")
const PAGE_WIDTH := 560.0
const TOUCH_SIZE := Vector2(140, 44)
const TIP_KEYS := [
	"TIP_01", "TIP_02", "TIP_03", "TIP_04", "TIP_05", "TIP_06",
	"TIP_07", "TIP_08", "TIP_09", "TIP_10", "TIP_11", "TIP_12",
]

var _settings: Node
var _picker: Control
var _exec_command: Callable


## The campaign host supplies the adapter that stamps and applies orders.
func configure(command: Callable) -> void:
	_exec_command = command
	if is_instance_valid(_settings):
		_configure_settings()


## The Android back button closes settings or the nation picker first; from the title it quits.
func _notification(what: int) -> void:
	if what != NOTIFICATION_WM_GO_BACK_REQUEST:
		return
	if is_instance_valid(_settings):
		_close_settings()
	elif is_instance_valid(_picker):
		_close_picker()
	else:
		get_tree().quit()


func _ready() -> void:
	get_tree().quit_on_go_back = false
	TranslationServer.add_translation(ENGLISH)
	var background := ColorRect.new()
	background.color = Color(0.957, 0.925, 0.847)
	background.mouse_filter = Control.MOUSE_FILTER_IGNORE
	background.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(background)
	var margin := MarginContainer.new()
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	for side: String in ["left", "top", "right", "bottom"]:
		margin.add_theme_constant_override("margin_" + side, 16)
	add_child(margin)
	var center := CenterContainer.new()
	margin.add_child(center)
	var page := VBoxContainer.new()
	var page_width := minf(PAGE_WIDTH, maxf(1.0, get_viewport_rect().size.x - 32.0))
	page.custom_minimum_size = Vector2(page_width, 0)
	page.add_theme_constant_override("separation", 6)
	center.add_child(page)
	page.add_child(_label("Kicker", "UI_TITLE_KICKER", true))
	page.add_child(_label("Heading", "UI_TITLE", true, 44))
	page.add_child(_label("Subtitle", "UI_TITLE_SUBTITLE"))
	page.add_child(_label("Intro", "UI_TITLE_INTRO", true))
	var tip := _label("Tip", _pick_tip_key(), true)
	tip.add_theme_font_size_override("font_size", 12)
	page.add_child(tip)
	page.add_child(_continue_button())
	var buttons := HBoxContainer.new()
	buttons.alignment = BoxContainer.ALIGNMENT_CENTER
	buttons.add_theme_constant_override("separation", 12)
	page.add_child(buttons)
	buttons.add_child(_button("NewGame", "UI_NEW_GAME", _start_game))
	buttons.add_child(_button("Settings", "UI_SETTINGS", _open_settings))


func _label(node_name: String, key: String, wrap := false, font_size := 0) -> Label:
	var label := Label.new()
	label.name = node_name
	label.text = tr(key)
	label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	if wrap:
		label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	if font_size > 0:
		label.add_theme_font_size_override("font_size", font_size)
	return label


func _pick_tip_key() -> String:
	var rng := RandomNumberGenerator.new()
	rng.seed = Time.get_ticks_usec()
	return TIP_KEYS[rng.randi_range(0, TIP_KEYS.size() - 1)]


func _button(node_name: String, key: String, action: Callable) -> Button:
	var button := Button.new()
	button.name = node_name
	button.text = tr(key)
	button.custom_minimum_size = TOUCH_SIZE
	button.pressed.connect(action)
	return button


## PLAY6b: Continue loads the newest readable save. It stays hidden when there is none.
func _continue_button() -> Button:
	var newest := _newest_save()
	var button := _button("Continue", "UI_CONTINUE", _continue_game.bind(str(newest.get("slot", ""))))
	button.custom_minimum_size = Vector2(300, 44)
	button.visible = not newest.is_empty()
	if not newest.is_empty():
		button.text = tr("UI_CONTINUE_INFO") % [str(newest.get("player", "")), int(newest.get("year", 1836))]
	return button


func _newest_save() -> Dictionary:
	var host := get_node_or_null("/root/CampaignHost")
	if host == null:
		return {}
	for row in host.call("ListSaves"):
		if row is Dictionary and not bool(row.get("broken", false)):
			return row
	return {}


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
