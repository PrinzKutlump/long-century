extends Control

## Port of the JavaScript settings sheet (GD24b and GD24c).
## The cheat row appears only in test builds and only when the host supplies the
## ExecCommand adapter, so a release build and a bare scene show no cheat.

signal closed

const Palettes = preload("res://map/palettes.gd")
const TOUCH_SIZE := Vector2(64, 44)
const BASE_FONT_SIZE := 16
const TEXT_SCALES: Array[float] = [0.9, 1.0, 1.12, 1.25, 1.5]
const TEXT_KEYS := ["UI_SMALL", "UI_MEDIUM", "UI_LARGE", "UI_TEXT_125", "UI_TEXT_150"]
const CREDIT_TEXT := "Historical boundaries: Cliopatria, Seshat Global History Databank, CC BY 4.0 (doi:10.1038/s41597-025-04516-9)."
const CRASH_REPORT = preload("res://crash_report.gd")
const Store = preload("res://ui/settings_store.gd")

var _sound_on := true
var _text_scale := 1.0
var crash_settings_path := CRASH_REPORT.SETTINGS_PATH
var exec_command: Callable
var _test_build := OS.is_debug_build()
var _cheat_uses := 0
var _cheat_hint: Label


func _ready() -> void:
	_sound_on = Store.sound_on
	_text_scale = Store.text_scale
	_build()
	_apply_text_scale()


func _build() -> void:
	var backdrop := ColorRect.new()
	backdrop.color = Color(0, 0, 0, 0.45)
	backdrop.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(backdrop)
	var margin := MarginContainer.new()
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	for side: String in ["left", "top", "right", "bottom"]:
		margin.add_theme_constant_override("margin_" + side, 16)
	add_child(margin)
	var dialog := PanelContainer.new()
	margin.add_child(dialog)
	var body := VBoxContainer.new()
	body.add_theme_constant_override("separation", 8)
	dialog.add_child(body)
	var header := HBoxContainer.new()
	body.add_child(header)
	var heading := Label.new()
	heading.name = "Title"
	heading.text = tr("UI_SETTINGS")
	heading.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	header.add_child(heading)
	var close := Button.new()
	close.name = "Close"
	close.text = tr("UI_CLOSE")
	close.custom_minimum_size = TOUCH_SIZE
	close.pressed.connect(func(): closed.emit())
	header.add_child(close)
	var scroll := ScrollContainer.new()
	scroll.name = "Scroll"
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(scroll)
	var rows := VBoxContainer.new()
	rows.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	rows.add_theme_constant_override("separation", 12)
	scroll.add_child(rows)
	rows.add_child(_sound_row())
	rows.add_child(_text_row())
	rows.add_child(_palette_row())
	rows.add_child(_crash_row())
	rows.add_child(_credit_row())
	if OS.is_debug_build() and _test_build and exec_command.is_valid():
		rows.add_child(_cheat_row())


func _sound_row() -> HBoxContainer:
	var row := HBoxContainer.new()
	var label := Label.new()
	label.text = tr("UI_SOUND")
	label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	row.add_child(label)
	var toggle := CheckButton.new()
	toggle.name = "SoundToggle"
	toggle.button_pressed = _sound_on
	toggle.custom_minimum_size = Vector2(44, 44)
	toggle.toggled.connect(_set_sound)
	row.add_child(toggle)
	return row


func _text_row() -> VBoxContainer:
	var column := VBoxContainer.new()
	var label := Label.new()
	label.text = tr("UI_TEXT_SIZE")
	column.add_child(label)
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 6)
	column.add_child(row)
	var group := ButtonGroup.new()
	for index in TEXT_SCALES.size():
		var button := Button.new()
		button.name = "TextSize%d" % index
		button.text = tr(TEXT_KEYS[index])
		button.toggle_mode = true
		button.button_group = group
		button.custom_minimum_size = TOUCH_SIZE
		button.button_pressed = is_equal_approx(TEXT_SCALES[index], _text_scale)
		button.pressed.connect(_pick_text_scale.bind(TEXT_SCALES[index]))
		row.add_child(button)
	return column


func _palette_row() -> VBoxContainer:
	var column := VBoxContainer.new()
	column.name = "Palette"
	var label := Label.new()
	label.name = "PaletteHeading"
	label.text = tr("UI_PALETTE_HEAD")
	column.add_child(label)
	var row := HBoxContainer.new()
	row.name = "PaletteButtons"
	row.add_theme_constant_override("separation", 6)
	column.add_child(row)
	var group := ButtonGroup.new()
	var choices := [
		["normal", "UI_PALETTE_NORMAL"],
		["red_green", "UI_PALETTE_RED_GREEN"],
		["blue_yellow", "UI_PALETTE_BLUE_YELLOW"],
	]
	for index in choices.size():
		var choice: Array = choices[index]
		var button := Button.new()
		button.name = "Palette%d" % index
		button.text = tr(choice[1])
		button.toggle_mode = true
		button.button_group = group
		button.custom_minimum_size = TOUCH_SIZE
		button.button_pressed = choice[0] == Palettes.current
		button.pressed.connect(_set_palette.bind(choice[0]))
		row.add_child(button)
	return column


func _crash_row() -> HBoxContainer:
	var row := HBoxContainer.new()
	var label := Label.new()
	label.text = tr("CRASH_SETTINGS")
	label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	row.add_child(label)
	var toggle := CheckButton.new()
	toggle.name = "CrashReportsToggle"
	toggle.button_pressed = _crash_allowed()
	toggle.custom_minimum_size = Vector2(44, 44)
	toggle.toggled.connect(_set_crash_allowed)
	row.add_child(toggle)
	return row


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
	if Palettes.set_current(palette_name):
		Store.save()


## The host supplies the ExecCommand route and says whether this is a test build.
## Call it before the scene enters the tree, or again to refresh the rows.
func configure(command: Callable, test_build: bool = OS.is_debug_build()) -> void:
	exec_command = command
	_test_build = test_build
	if is_inside_tree():
		for child in get_children():
			remove_child(child)
			child.queue_free()
		_build()
		_apply_text_scale()


func _credit_row() -> Label:
	var credit := Label.new()
	credit.name = "Credit"
	credit.text = CREDIT_TEXT
	credit.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	credit.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return credit


func _cheat_row() -> VBoxContainer:
	var column := VBoxContainer.new()
	column.name = "Cheats"
	var button := Button.new()
	button.name = "CheatButton"
	button.text = tr("UI_CHEAT_ADD")
	button.custom_minimum_size = TOUCH_SIZE
	button.pressed.connect(_add_cheat)
	column.add_child(button)
	_cheat_hint = Label.new()
	_cheat_hint.name = "CheatHint"
	_cheat_hint.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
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
	Store.sound_on = enabled
	Store.apply_sound()
	Store.save()


## The text buttons save the size; _set_text_scale itself stays unsaved (cheat_test.gd calls it).
func _pick_text_scale(scale: float) -> void:
	_set_text_scale(scale)
	Store.text_scale = scale
	Store.save()


func _set_text_scale(scale: float) -> void:
	_text_scale = scale
	_apply_text_scale()


func _apply_text_scale() -> void:
	var scaled := theme.duplicate() as Theme
	scaled.default_font_size = roundi(BASE_FONT_SIZE * _text_scale)
	theme = scaled
