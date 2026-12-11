extends Control

## Port of the JavaScript settings sheet (GD24b). The cheat belongs to GD24c.

signal closed
signal new_game_requested

const SETTINGS_PATH := "user://settings.cfg"
const BASE_FONT_SIZE := 16
const TOUCH_SIZE := Vector2(64, 44)
const TEXT_SCALES: Array[float] = [0.9, 1.0, 1.12, 1.25, 1.5]
const TEXT_KEYS := ["UI_SMALL", "UI_MEDIUM", "UI_LARGE", "UI_TEXT_125", "UI_TEXT_150"]

var _sound_on := true
var _text_scale := 1.0


func _ready() -> void:
	_load_options()
	_build()
	_apply_text_scale()
	_apply_sound()


func _build() -> void:
	var backdrop := ColorRect.new()
	backdrop.name = "Backdrop"
	backdrop.color = Color(0, 0, 0, 0.45)
	backdrop.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(backdrop)

	var margin := MarginContainer.new()
	margin.name = "Margin"
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	for side: String in ["left", "top", "right", "bottom"]:
		margin.add_theme_constant_override("margin_" + side, 16)
	add_child(margin)

	var dialog := PanelContainer.new()
	dialog.name = "Dialog"
	margin.add_child(dialog)

	var body := VBoxContainer.new()
	body.name = "Body"
	body.add_theme_constant_override("separation", 8)
	dialog.add_child(body)

	var header := HBoxContainer.new()
	header.name = "Header"
	body.add_child(header)

	var heading := Label.new()
	heading.name = "Title"
	heading.text = tr("UI_SETTINGS")
	heading.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	heading.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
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
	rows.name = "Rows"
	rows.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	rows.add_theme_constant_override("separation", 12)
	scroll.add_child(rows)

	_build_sound_row(rows)
	_build_text_row(rows)
	_build_game_row(rows)


func _build_sound_row(parent: VBoxContainer) -> void:
	var row := HBoxContainer.new()
	row.name = "SoundRow"
	parent.add_child(row)

	var label := Label.new()
	label.text = tr("UI_SOUND")
	label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	row.add_child(label)

	var toggle := CheckButton.new()
	toggle.name = "SoundToggle"
	toggle.button_pressed = _sound_on
	toggle.custom_minimum_size = Vector2(0, 44)
	toggle.toggled.connect(_set_sound)
	row.add_child(toggle)


func _build_text_row(parent: VBoxContainer) -> void:
	var label := Label.new()
	label.text = tr("UI_TEXT_SIZE")
	parent.add_child(label)

	var row := HBoxContainer.new()
	row.name = "TextSizeRow"
	row.add_theme_constant_override("separation", 6)
	parent.add_child(row)

	var group := ButtonGroup.new()
	for index in TEXT_SCALES.size():
		var button := Button.new()
		button.name = "TextSize%d" % index
		button.text = tr(TEXT_KEYS[index])
		button.toggle_mode = true
		button.button_group = group
		button.custom_minimum_size = TOUCH_SIZE
		button.button_pressed = is_equal_approx(TEXT_SCALES[index], _text_scale)
		button.pressed.connect(_set_text_scale.bind(TEXT_SCALES[index]))
		row.add_child(button)


func _build_game_row(parent: VBoxContainer) -> void:
	var row := HBoxContainer.new()
	row.name = "GameRow"
	parent.add_child(row)

	var new_game := Button.new()
	new_game.name = "NewGame"
	new_game.text = tr("UI_NEW_GAME")
	new_game.custom_minimum_size = Vector2(140, 44)
	new_game.pressed.connect(func(): new_game_requested.emit())
	row.add_child(new_game)


func _set_sound(enabled: bool) -> void:
	_sound_on = enabled
	_apply_sound()
	_save_options()


func _apply_sound() -> void:
	var master := AudioServer.get_bus_index("Master")
	if master >= 0:
		AudioServer.set_bus_mute(master, not _sound_on)


func _set_text_scale(scale: float) -> void:
	_text_scale = scale
	_apply_text_scale()
	_save_options()


func _apply_text_scale() -> void:
	var scaled := theme.duplicate() as Theme
	scaled.default_font_size = roundi(BASE_FONT_SIZE * _text_scale)
	theme = scaled


func _load_options() -> void:
	var config := ConfigFile.new()
	if config.load(SETTINGS_PATH) != OK:
		return
	_sound_on = bool(config.get_value("options", "sound", true))
	_text_scale = float(config.get_value("options", "text_scale", 1.0))


func _save_options() -> void:
	var config := ConfigFile.new()
	config.set_value("options", "sound", _sound_on)
	config.set_value("options", "text_scale", _text_scale)
	config.save(SETTINGS_PATH)
