extends Control

## ADS1e (#1509): first-run ad consent (EU/UK wording shared with other regions).
## No ad request may be made until the player chooses; the choice is stored locally.
## The game itself makes no network calls, and refusing consent leaves the full offline game.

signal consent_chosen(allowed: bool)

const ENGLISH = preload("res://ui/strings.en.translation")
const SETTINGS_PATH := "user://ads_consent.cfg"
const TOUCH_SIZE := Vector2(150, 44)
const EU_UK := [
	"AT", "BE", "BG", "HR", "CY", "CZ", "DK", "EE", "FI", "FR", "DE", "GR", "HU", "IE", "IT",
	"LV", "LT", "LU", "MT", "NL", "PL", "PT", "RO", "SK", "SI", "ES", "SE", "GB", "UK",
]

var locale := ""
var settings_path := SETTINGS_PATH
var has_choice := false
var consent_allowed := false
var _settings := ConfigFile.new()
var _loaded := false
var _force_open := false
var _panel: PanelContainer
var _title: Label
var _body: Label
var _accept: Button
var _refuse: Button
var _change: Button


func _ready() -> void:
	TranslationServer.add_translation(ENGLISH)
	if locale.is_empty():
		locale = OS.get_locale()
	_build()
	_load()
	_refresh()


## The host may pass the store/device locale and a test settings path before adding the node.
func configure(region: String = "", settings_file: String = "") -> void:
	if not region.is_empty():
		locale = region
	if not settings_file.is_empty():
		settings_path = settings_file
	_settings = ConfigFile.new()
	_loaded = false
	if is_inside_tree():
		_load()
		_refresh()


static func region_of(locale_code: String) -> String:
	var code := locale_code.split(".")[0].replace("-", "_").to_upper()
	var parts := code.split("_")
	if parts.size() > 1 and parts[parts.size() - 1].length() == 2:
		return parts[parts.size() - 1]
	for part in parts:
		if part.length() == 2:
			return part
	return code.substr(0, 2)


static func is_eu_or_uk(locale_code: String) -> bool:
	return region_of(locale_code) in EU_UK


func is_eu_uk() -> bool:
	return is_eu_or_uk(locale)


## True only after an explicit yes. False before any choice and after a refusal.
func can_request_ads() -> bool:
	_load()
	return has_choice and consent_allowed


func consent_needed() -> bool:
	_load()
	return not has_choice


func open_consent() -> void:
	_force_open = true
	_refresh()


func accept() -> void:
	_record(true)


func refuse() -> void:
	_record(false)


func _record(allowed: bool) -> void:
	if not _load():
		_load()
	has_choice = true
	consent_allowed = allowed
	_settings.set_value("ads", "chosen", true)
	_settings.set_value("ads", "consent", allowed)
	_settings.set_value("ads", "region", region_of(locale))
	_settings.save(settings_path)
	_force_open = false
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
	_title.text = tr("ADS_CONSENT_TITLE")
	_title.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	body.add_child(_title)
	_body = Label.new()
	_body.name = "ConsentBody"
	_body.text = tr("ADS_CONSENT_BODY")
	_body.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_body.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(_body)
	_accept = _button("AllowButton", "ADS_CONSENT_ALLOW", accept)
	body.add_child(_accept)
	_refuse = _button("RefuseButton", "ADS_CONSENT_REFUSE", refuse)
	body.add_child(_refuse)
	_change = _button("ChangeConsentButton", "ADS_CONSENT_CHANGE", open_consent)
	_change.visible = false
	body.add_child(_change)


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
		has_choice = bool(_settings.get_value("ads", "chosen", false))
		consent_allowed = has_choice and bool(_settings.get_value("ads", "consent", false))
	else:
		has_choice = false
		consent_allowed = false
	_loaded = true
	return true


func _refresh() -> void:
	if not is_instance_valid(_panel):
		return
	var is_open := _force_open or not has_choice
	_panel.visible = is_open
	visible = is_open
	if is_instance_valid(_title):
		_title.text = tr("ADS_CONSENT_TITLE")
	if is_instance_valid(_body):
		_body.text = tr("ADS_CONSENT_BODY")
	if is_instance_valid(_accept):
		_accept.text = tr("ADS_CONSENT_ALLOW")
	if is_instance_valid(_refuse):
		_refuse.text = tr("ADS_CONSENT_REFUSE")
	if is_instance_valid(_change):
		_change.visible = false
