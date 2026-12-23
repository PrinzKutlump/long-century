extends Control

## The old game's title page and nation list (B608; src/ui5.js showStart). Landscape-safe, string-table text.

const SHELL_SCENE := "res://ui/shell.tscn"
const SETTINGS_SCENE = preload("res://ui/settings.tscn")
const NATION_PICKER = preload("res://ui/nation_picker.gd")
const PAGE = preload("res://ui/title_page.gd")
const LOOK = preload("res://ui/parchment.gd")
const ENGLISH = preload("res://ui/strings.en.translation")
const PAGE_WIDTH := 560.0
const EDGE := 11.0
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


## The Android back button closes settings first; from the title it quits.
func _notification(what: int) -> void:
	if what != NOTIFICATION_WM_GO_BACK_REQUEST:
		return
	if is_instance_valid(_settings):
		_close_settings()
	else:
		get_tree().quit()


## One scrolling page as in the old game: the framed title, then the nations.
func _ready() -> void:
	get_tree().quit_on_go_back = false
	TranslationServer.add_translation(ENGLISH)
	add_child(PAGE.background())
	var scroll := ScrollContainer.new()
	scroll.name = "Scroll"
	scroll.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll.vertical_scroll_mode = ScrollContainer.SCROLL_MODE_SHOW_NEVER
	add_child(scroll)
	var margin := MarginContainer.new()
	margin.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	for side: String in ["left", "top", "right"]:
		margin.add_theme_constant_override("margin_" + side, int(EDGE))
	margin.add_theme_constant_override("margin_bottom", 48)
	scroll.add_child(margin)
	var column := VBoxContainer.new()
	column.add_theme_constant_override("separation", 18)
	margin.add_child(column)
	var width := get_viewport_rect().size.x - EDGE * 2.0
	column.add_child(_title_frame(minf(PAGE_WIDTH, width)))
	_picker = NATION_PICKER.new()
	_picker.name = "NationPicker"
	_picker.page_width = width
	column.add_child(_picker)
	_picker.nation_chosen.connect(_on_nation_chosen)
	var host := get_node_or_null("/root/CampaignHost")
	if host != null:
		_picker.show_nations(host.call("ListNations"))


func _title_frame(width: float) -> Control:
	var frame := PAGE.frame()
	frame.name = "TitlePage"
	frame.custom_minimum_size.x = width
	frame.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	var page := VBoxContainer.new()
	page.name = "Page"
	page.add_theme_constant_override("separation", 4)
	frame.add_child(page)
	var inner := width - 48.0
	page.add_child(PAGE.skyline(minf(440.0, inner)))
	page.add_child(_label("Kicker", "UI_TITLE_KICKER", 15, LOOK.MUTED, LOOK.ITALIC))
	var heading := LOOK.smallcaps(tr("UI_TITLE"), 36, LOOK.RED, true)
	heading.name = "Heading"
	page.add_child(heading)
	page.add_child(_label("Subtitle", "UI_TITLE_SUBTITLE", 18, LOOK.INK, LOOK.ITALIC))
	page.add_child(PAGE.ornament())
	page.add_child(PAGE.intro(tr("UI_TITLE_INTRO"), inner))
	page.add_child(_label("Hint", "UI_TITLE_HINT", 14, LOOK.MUTED, LOOK.REGULAR))
	page.add_child(_continue_button())
	page.add_child(_label("Tip", _pick_tip_key(), 13, LOOK.MUTED, LOOK.ITALIC))
	var settings := LOOK.pill(tr("UI_SETTINGS"))
	settings.name = "Settings"
	settings.custom_minimum_size = TOUCH_SIZE
	settings.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	settings.pressed.connect(_open_settings)
	page.add_child(settings)
	var choose := LOOK.smallcaps(tr("NP_CHOOSE"), 21, LOOK.INK, true)
	choose.name = "Choose"
	page.add_child(choose)
	page.add_child(_label("Dates", "NP_DATES", 15, LOOK.MUTED, LOOK.ITALIC))
	page.add_child(_difficulty_pills())
	return frame


func _difficulty_pills() -> HFlowContainer:
	var row := HFlowContainer.new()
	row.add_theme_constant_override("h_separation", 6)
	var group := ButtonGroup.new()
	for item: Array in [["all", "NP_FILTER_ALL"], ["easy", "NP_EASY"], ["medium", "NP_MEDIUM"], ["hard", "NP_HARD"]]:
		var button := LOOK.pill(tr(item[1]))
		button.name = "Filter_" + str(item[0])
		button.toggle_mode = true
		button.button_group = group
		button.button_pressed = item[0] == "all"
		var chosen := LOOK.padded(LOOK.box(LOOK.PANEL.lerp(LOOK.GOLD, 0.14), LOOK.GOLD, 999, 2), 15, 6)
		button.add_theme_stylebox_override("pressed", chosen)
		button.add_theme_stylebox_override("hover_pressed", chosen)
		button.pressed.connect(func(): _picker.set_filter(item[0]))
		row.add_child(button)
	return row


func _label(node_name: String, key: String, size: int, color: Color, font: Font) -> Label:
	var label := LOOK.label(tr(key), size, color, font)
	label.name = node_name
	label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	return label


func _pick_tip_key() -> String:
	var rng := RandomNumberGenerator.new()
	rng.seed = Time.get_ticks_usec()
	return TIP_KEYS[rng.randi_range(0, TIP_KEYS.size() - 1)]


## PLAY6b: Continue loads the newest readable save. It stays hidden when there is none.
func _continue_button() -> Button:
	var newest := _newest_save()
	var button := LOOK.pill(tr("UI_CONTINUE"), true, 17)
	button.name = "Continue"
	button.pressed.connect(_continue_game.bind(str(newest.get("slot", ""))))
	button.visible = not newest.is_empty()
	if not newest.is_empty():
		button.text = tr("UI_CONTINUE_INFO") % [_nation_name(str(newest.get("player", ""))), int(newest.get("year", 1836))]
	return button


## The save stores a tag; show the nation's name when the 1836 list has it.
func _nation_name(tag: String) -> String:
	var host := get_node_or_null("/root/CampaignHost")
	for row in host.call("ListNations"):
		if str(row.get("tag", "")) == tag:
			return str(row.get("name", tag))
	return tag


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


func _on_nation_chosen(tag: String) -> void:
	get_node("/root/CampaignHost").call("StartNewGame", 7, tag)
	if ResourceLoader.exists(SHELL_SCENE):
		get_tree().change_scene_to_file(SHELL_SCENE)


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
