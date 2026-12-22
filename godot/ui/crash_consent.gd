class_name CrashConsent
extends Control
## CRASH1a (#1514, B403): one-time crash report consent screen.
## No network call is made here; the choice is stored locally and reports are
## sent only after an explicit Allow.
signal consent_chosen(allowed: bool)
const ENGLISH = preload("res://ui/strings.en.translation")
const SETTINGS_PATH := "user://crash_consent.cfg"
const TOUCH_SIZE := Vector2(150, 44)
var settings_path := SETTINGS_PATH
var has_choice := false
var consent_allowed := false
var _settings := ConfigFile.new()
var _loaded := false
var _panel: PanelContainer
var _title: Label
var _body: Label
var _allow: Button
var _not_now: Button
func _ready() -> void:
	TranslationServer.add_translation(ENGLISH)
	_build()
	_load()
	_refresh()
## The host or test may pass a settings file before adding the node to the tree.
func configure(settings_file: String = "") -> void:
	if not settings_file.is_empty():
		settings_path = settings_file
	_settings = ConfigFile.new()
	_loaded = false
	if is_inside_tree():
		_load()
		_refresh()
## True only after an explicit Allow; false before any choice and after Not now.
func can_send_reports() -> bool:
	_load()
	return has_choice and consent_allowed
func allow() -> void:
	_record(true)
func not_now() -> void:
	_record(false)
func _record(allowed: bool) -> void:
	if not _load():
		_load()
	has_choice = true
	consent_allowed = allowed
	_settings.set_value("crash", "has_choice", true)
	_settings.set_value("crash", "allowed", allowed)
	_settings.save(settings_path)
	_refresh()
	consent_chosen.emit(allowed)
func _build() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	var backdrop := ColorRect.new()
	backdrop.color = Color(0, 0, 0, 0.45)
	backdrop.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(backdrop)
	var margin := MarginContainer.new()
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	for side: String in ["left", "top", "right", "bottom"]:
		margin.add_theme_constant_override("margin_" + side, 16)
	add_child(margin)
	_panel = PanelContainer.new()
	_panel.name = "ConsentPanel"
	margin.add_child(_panel)
	var body := VBoxContainer.new()
	body.name = "ConsentRows"
	body.add_theme_constant_override("separation", 10)
	_panel.add_child(body)
	_title = Label.new()
	_title.name = "ConsentTitle"
	_title.text = tr("CRASH_TITLE")
	_title.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	body.add_child(_title)
	_body = Label.new()
	_body.name = "ConsentBody"
	_body.text = tr("CRASH_BODY")
	_body.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_body.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(_body)
	_allow = _button("AllowButton", "CRASH_ALLOW", allow)
	body.add_child(_allow)
	_not_now = _button("NotNowButton", "CRASH_NOT_NOW", not_now)
	body.add_child(_not_now)
func _button(node_name: String, key: String, action: Callable) -> Button:
	var button := Button.new()
	button.name = node_name
	button.text = tr(key)
	button.custom_minimum_size = TOUCH_SIZE
	button.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	button.pressed.connect(action)
	return button
func _load() -> bool:
	if _loaded:
		return true
	_settings = ConfigFile.new()
	if _settings.load(settings_path) == OK:
		has_choice = bool(_settings.get_value("crash", "has_choice", false))
		consent_allowed = has_choice and bool(_settings.get_value("crash", "allowed", false))
	else:
		has_choice = false
		consent_allowed = false
	_loaded = true
	return true
func _refresh() -> void:
	if not is_instance_valid(_panel):
		return
	var is_open := not has_choice
	_panel.visible = is_open
	visible = is_open
	if is_instance_valid(_title):
		_title.text = tr("CRASH_TITLE")
	if is_instance_valid(_body):
		_body.text = tr("CRASH_BODY")
	if is_instance_valid(_allow):
		_allow.text = tr("CRASH_ALLOW")
	if is_instance_valid(_not_now):
		_not_now.text = tr("CRASH_NOT_NOW")
