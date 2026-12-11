extends Control

## Port of the JavaScript title page (GD24b). Landscape-safe, string-table text.

const SHELL_SCENE := "res://ui/shell.tscn"
const SETTINGS_SCENE = preload("res://ui/settings.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
const PAGE_WIDTH := 560.0
const TOUCH_SIZE := Vector2(140, 44)

var _settings_layer: Node


func _ready() -> void:
	TranslationServer.add_translation(ENGLISH)
	_build_page()


func _build_page() -> void:
	var background := ColorRect.new()
	background.name = "Background"
	background.color = Color(0.957, 0.925, 0.847)
	background.mouse_filter = Control.MOUSE_FILTER_IGNORE
	background.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(background)

	var margin := MarginContainer.new()
	margin.name = "Margin"
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	for side: String in ["left", "top", "right", "bottom"]:
		margin.add_theme_constant_override("margin_" + side, 16)
	add_child(margin)

	var center := CenterContainer.new()
	center.name = "Center"
	margin.add_child(center)

	var page := VBoxContainer.new()
	page.name = "Page"
	page.custom_minimum_size = Vector2(PAGE_WIDTH, 0)
	page.add_theme_constant_override("separation", 10)
	center.add_child(page)

	var kicker := Label.new()
	kicker.name = "Kicker"
	kicker.text = tr("UI_TITLE_KICKER")
	kicker.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	kicker.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	page.add_child(kicker)

	var heading := Label.new()
	heading.name = "Heading"
	heading.text = tr("UI_TITLE")
	heading.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	heading.add_theme_font_size_override("font_size", 44)
	page.add_child(heading)

	var subtitle := Label.new()
	subtitle.name = "Subtitle"
	subtitle.text = tr("UI_TITLE_SUBTITLE")
	subtitle.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	page.add_child(subtitle)

	var intro := Label.new()
	intro.name = "Intro"
	intro.text = tr("UI_TITLE_INTRO")
	intro.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	intro.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	page.add_child(intro)

	var buttons := HBoxContainer.new()
	buttons.name = "Buttons"
	buttons.alignment = BoxContainer.ALIGNMENT_CENTER
	buttons.add_theme_constant_override("separation", 12)
	page.add_child(buttons)

	var new_game := Button.new()
	new_game.name = "NewGame"
	new_game.text = tr("UI_NEW_GAME")
	new_game.custom_minimum_size = TOUCH_SIZE
	new_game.pressed.connect(_start_game)
	buttons.add_child(new_game)

	var settings_button := Button.new()
	settings_button.name = "Settings"
	settings_button.text = tr("UI_SETTINGS")
	settings_button.custom_minimum_size = TOUCH_SIZE
	settings_button.pressed.connect(_open_settings)
	buttons.add_child(settings_button)


func _start_game() -> void:
	if ResourceLoader.exists(SHELL_SCENE):
		get_tree().change_scene_to_file(SHELL_SCENE)


func _open_settings() -> void:
	if is_instance_valid(_settings_layer):
		return
	_settings_layer = SETTINGS_SCENE.instantiate()
	_settings_layer.connect("closed", _close_settings)
	_settings_layer.connect("new_game_requested", _start_game)
	add_child(_settings_layer)


func _close_settings() -> void:
	if is_instance_valid(_settings_layer):
		_settings_layer.queue_free()
	_settings_layer = null
