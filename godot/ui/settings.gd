extends Control

## Port of the JavaScript settings sheet (GD24b and GD24c).
## The cheat row appears only in test builds and only when the host supplies the
## ExecCommand adapter, so a release build and a bare scene show no cheat.

signal closed

const Palettes = preload("res://map/palettes.gd")
const UI = preload("res://ui/parchment.gd")
const SWITCH_ON = preload("res://art/ui/switch_on.svg")
const SWITCH_OFF = preload("res://art/ui/switch_off.svg")
const SHEET_WIDTH := 560.0
const TOUCH_SIZE := Vector2(64, 44)
const BASE_FONT_SIZE := 16
const TEXT_SCALES: Array[float] = [0.9, 1.0, 1.12, 1.25, 1.5]
const TEXT_KEYS := ["UI_SMALL", "UI_MEDIUM", "UI_LARGE", "UI_TEXT_125", "UI_TEXT_150"]
const CREDIT_TEXT := "Historical boundaries: Cliopatria, Seshat Global History Databank, CC BY 4.0 (doi:10.1038/s41597-025-04516-9)."
const CRASH_REPORT = preload("res://crash_report.gd")

var _sound_on := true
var _text_scale := 1.0
var crash_settings_path := CRASH_REPORT.SETTINGS_PATH
var exec_command: Callable
var _test_build := OS.is_debug_build()
var _cheat_uses := 0
var _cheat_hint: Label


func _ready() -> void:
	_build()
	_apply_text_scale()
	_apply_sound()


func _build() -> void:
	var backdrop := ColorRect.new()
	backdrop.color = Color(0.12, 0.07, 0.02, 0.6)
	backdrop.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(backdrop)
	var dialog := PanelContainer.new()
	dialog.name = "Sheet"
	dialog.anchor_left = 0.5
	dialog.anchor_right = 0.5
	dialog.anchor_bottom = 1.0
	dialog.offset_left = -SHEET_WIDTH * 0.5
	dialog.offset_right = SHEET_WIDTH * 0.5
	dialog.offset_top = 8
	dialog.offset_bottom = -8
	dialog.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.PANEL, UI.LINE2, 3, 2, 18), 22, 14))
	dialog.draw.connect(_draw_frame.bind(dialog))
	add_child(dialog)
	var body := VBoxContainer.new()
	body.add_theme_constant_override("separation", 6)
	dialog.add_child(body)
	body.add_child(_header())
	body.add_child(_rule())
	var scroll := ScrollContainer.new()
	scroll.name = "Scroll"
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll.vertical_scroll_mode = ScrollContainer.SCROLL_MODE_SHOW_NEVER
	scroll.scroll_deadzone = 10
	scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(scroll)
	var rows := VBoxContainer.new()
	rows.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	rows.add_theme_constant_override("separation", 6)
	scroll.add_child(rows)
	rows.add_child(_section("UI_SECTION_PLAY"))
	rows.add_child(_sound_row())
	rows.add_child(_section("UI_SECTION_LOOK"))
	rows.add_child(_text_row())
	rows.add_child(_palette_row())
	rows.add_child(_section("UI_SECTION_PRIVACY"))
	rows.add_child(_crash_row())
	rows.add_child(_section("UI_SECTION_ABOUT"))
	rows.add_child(_credit_row())
	if OS.is_debug_build() and _test_build and exec_command.is_valid():
		rows.add_child(_cheat_row())


func _header() -> HBoxContainer:
	var header := HBoxContainer.new()
	var heading := UI.smallcaps(tr("UI_SETTINGS"), _size(24), UI.RED)
	heading.name = "Title"
	heading.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	header.add_child(heading)
	var close := Button.new()
	close.name = "Close"
	close.text = "×"
	close.tooltip_text = tr("UI_CLOSE")
	close.custom_minimum_size = Vector2(44, 44)
	close.add_theme_font_override("font", UI.REGULAR)
	close.add_theme_font_size_override("font_size", 24)
	UI.style_button(close, UI.box(Color("#FAF3E1"), Color(UI.LINE2, 0.75), 999, 1, 4))
	close.pressed.connect(func(): closed.emit())
	header.add_child(close)
	return header


## The red-dotted frame of the old game's sheets.
func _draw_frame(panel: Control) -> void:
	var size_now := panel.size
	panel.draw_rect(Rect2(Vector2(9, 9), size_now - Vector2(18, 18)), Color(UI.LINE2, 0.7), false, 1.0)
	for x in range(14, int(size_now.x) - 8, 11):
		panel.draw_circle(Vector2(x, 5), 1.4, UI.RED)
		panel.draw_circle(Vector2(x, size_now.y - 5), 1.4, UI.RED)
	for y in range(16, int(size_now.y) - 8, 11):
		panel.draw_circle(Vector2(5, y), 1.4, UI.RED)
		panel.draw_circle(Vector2(size_now.x - 5, y), 1.4, UI.RED)


func _rule() -> ColorRect:
	var line := ColorRect.new()
	line.color = Color(UI.LINE2, 0.6)
	line.custom_minimum_size.y = 1
	line.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return line


func _size(base: int) -> int:
	return roundi(base * _text_scale)


func _section(key: String) -> Control:
	return UI.smallcaps(tr(key), _size(19))


func _sound_row() -> CheckButton:
	var toggle := _switch("SoundToggle", tr("UI_SOUND"), _sound_on)
	toggle.toggled.connect(_set_sound)
	return toggle


## A whole-row switch with the old game's teal pill at the left (.switch).
func _switch(node_name: String, text: String, on: bool) -> CheckButton:
	var toggle := CheckButton.new()
	toggle.name = node_name
	toggle.text = text
	toggle.button_pressed = on
	toggle.custom_minimum_size = Vector2(44, 48)
	toggle.layout_direction = Control.LAYOUT_DIRECTION_RTL
	toggle.text_direction = Control.TEXT_DIRECTION_LTR
	toggle.alignment = HORIZONTAL_ALIGNMENT_RIGHT
	toggle.add_theme_font_override("font", UI.REGULAR)
	toggle.add_theme_font_size_override("font_size", _size(16))
	toggle.add_theme_constant_override("h_separation", 12)
	UI.style_button(toggle, StyleBoxEmpty.new())
	for suffix: String in ["", "_mirrored"]:
		toggle.add_theme_icon_override("checked" + suffix, SWITCH_ON)
		toggle.add_theme_icon_override("unchecked" + suffix, SWITCH_OFF)
	return toggle


## The old game's segmented choice (.seg): one track, the chosen pill raised.
func _segment(column: VBoxContainer, heading_key: String, row_name: String) -> HBoxContainer:
	var heading := UI.label(tr(heading_key), _size(14), UI.MUTED)
	heading.name = column.name + "Heading" if column.name == "Palette" else row_name + "Heading"
	column.add_child(heading)
	var track := PanelContainer.new()
	track.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	track.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.PANEL2, UI.LINE, 26), 3, 3))
	var row := HBoxContainer.new()
	row.name = row_name
	row.add_theme_constant_override("separation", 3)
	track.add_child(row)
	column.add_child(track)
	return row


func _choice(node_name: String, text: String, chosen: bool, group: ButtonGroup) -> Button:
	var button := Button.new()
	button.name = node_name
	button.text = text
	button.toggle_mode = true
	button.button_group = group
	button.button_pressed = chosen
	button.custom_minimum_size = TOUCH_SIZE
	button.add_theme_font_override("font", UI.BOLD)
	button.add_theme_font_size_override("font_size", _size(14))
	var flat := UI.padded(UI.box(Color.TRANSPARENT, Color.TRANSPARENT, 999), 12, 4)
	var raised := UI.padded(UI.box(Color("#FAF3E1"), UI.LINE2, 999, 1, 4), 12, 4)
	UI.style_button(button, flat, UI.MUTED, raised)
	button.add_theme_color_override("font_pressed_color", UI.INK)
	button.add_theme_color_override("font_hover_pressed_color", UI.INK)
	return button


func _text_row() -> VBoxContainer:
	var column := VBoxContainer.new()
	var row := _segment(column, "UI_TEXT_SIZE", "TextSizes")
	var group := ButtonGroup.new()
	for index in TEXT_SCALES.size():
		var chosen := is_equal_approx(TEXT_SCALES[index], _text_scale)
		var button := _choice("TextSize%d" % index, tr(TEXT_KEYS[index]), chosen, group)
		button.pressed.connect(_set_text_scale.bind(TEXT_SCALES[index]))
		row.add_child(button)
	return column


func _palette_row() -> VBoxContainer:
	var column := VBoxContainer.new()
	column.name = "Palette"
	var row := _segment(column, "UI_PALETTE_HEAD", "PaletteButtons")
	var group := ButtonGroup.new()
	var choices := [
		["normal", "UI_PALETTE_NORMAL"],
		["red_green", "UI_PALETTE_RED_GREEN"],
		["blue_yellow", "UI_PALETTE_BLUE_YELLOW"],
	]
	for index in choices.size():
		var choice: Array = choices[index]
		var button := _choice("Palette%d" % index, tr(choice[1]), choice[0] == Palettes.current, group)
		button.pressed.connect(_set_palette.bind(choice[0]))
		row.add_child(button)
	return column


func _crash_row() -> CheckButton:
	var toggle := _switch("CrashReportsToggle", tr("CRASH_SETTINGS"), _crash_allowed())
	toggle.toggled.connect(_set_crash_allowed)
	return toggle


func _crash_allowed() -> bool:
	var config := ConfigFile.new()
	if config.load(crash_settings_path) != OK:
		return false
	return bool(config.get_value("crash", "allowed", false))


func _set_crash_allowed(enabled: bool) -> void:
	var config := ConfigFile.new()
	config.load(crash_settings_path)
	config.set_value("crash", "allowed", enabled)
	config.set_value("crash", "has_choice", true)
	config.save(crash_settings_path)


func _set_palette(palette_name: String) -> void:
	Palettes.set_current(palette_name)


## The host supplies the ExecCommand route and says whether this is a test build.
## Call it before the scene enters the tree, or again to refresh the rows.
func configure(command: Callable, test_build: bool = OS.is_debug_build()) -> void:
	exec_command = command
	_test_build = test_build
	if is_inside_tree():
		_rebuild()


func _credit_row() -> Label:
	var credit := UI.label(CREDIT_TEXT, _size(13), UI.MUTED, UI.ITALIC)
	credit.name = "Credit"
	return credit


func _cheat_row() -> VBoxContainer:
	var column := VBoxContainer.new()
	column.name = "Cheats"
	var button := UI.pill(tr("UI_CHEAT_ADD"))
	button.name = "CheatButton"
	button.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	button.custom_minimum_size = TOUCH_SIZE
	button.pressed.connect(_add_cheat)
	column.add_child(button)
	_cheat_hint = UI.label("", _size(14), UI.MUTED, UI.ITALIC)
	_cheat_hint.name = "CheatHint"
	column.add_child(_cheat_hint)
	_update_cheat_hint()
	return column


func _add_cheat() -> void:
	if not _test_build or not exec_command.is_valid():
		return
	var result: Dictionary = exec_command.call({"kind": "cheat", "amount": 100000000})
	_cheat_uses = int(result.get("cheat", _cheat_uses + 1))
	_update_cheat_hint()


func _update_cheat_hint() -> void:
	if not is_instance_valid(_cheat_hint):
		return
	_cheat_hint.text = tr("UI_CHEAT_HINT") % [_cheat_uses, _cheat_uses * 100]


func _set_sound(enabled: bool) -> void:
	_sound_on = enabled
	_apply_sound()


func _apply_sound() -> void:
	var master := AudioServer.get_bus_index("Master")
	if master >= 0:
		AudioServer.set_bus_mute(master, not _sound_on)


func _set_text_scale(scale: float) -> void:
	_text_scale = scale
	_rebuild.call_deferred()


func _rebuild() -> void:
	for child in get_children():
		remove_child(child)
		child.queue_free()
	_build()
	_apply_text_scale()


func _apply_text_scale() -> void:
	var scaled := theme.duplicate() as Theme
	scaled.default_font_size = roundi(BASE_FONT_SIZE * _text_scale)
	theme = scaled
