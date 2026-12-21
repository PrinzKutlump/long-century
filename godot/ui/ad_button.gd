extends Button

## ADS1c (#1507): rewarded video button. It shows only outside the map and never
## while a campaign month is running. The ad request is emitted only when allowed;
## the host owns the ad plugin and the reward grant (ADS1d/ADS1e).

signal ad_requested

const ENGLISH = preload("res://ui/strings.en.translation")
const TOUCH_SIZE := Vector2(140, 44)

var month_running := false
var map_active := false
var consent_given := true
var _reason := ""


func _ready() -> void:
	TranslationServer.add_translation(ENGLISH)
	text = tr("ADS_WATCH")
	custom_minimum_size = TOUCH_SIZE
	text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	pressed.connect(_on_pressed)
	_refresh()


## True while the campaign month is advancing or a player choice is pending.
func set_month_running(running: bool) -> void:
	month_running = running
	_refresh()


## True while the map is the active screen; the ad button is hidden on the map.
func set_map_active(active: bool) -> void:
	map_active = active
	_refresh()


## False until the player has made an ad consent choice (set locally by ADS1e).
func set_consent(given: bool) -> void:
	consent_given = given
	_refresh()


func can_show() -> bool:
	return disabled_reason().is_empty()


## Plain-English reason the button cannot offer an ad, or empty when it can.
func disabled_reason() -> String:
	if month_running:
		return tr("ADS_PAUSE_FIRST")
	if map_active:
		return tr("ADS_NOT_ON_MAP")
	if not consent_given:
		return tr("ADS_CONSENT_NEEDED")
	return ""


func _refresh() -> void:
	_reason = disabled_reason()
	visible = can_show()
	disabled = not can_show()
	tooltip_text = _reason
	if is_inside_tree():
		text = tr("ADS_WATCH")


func _on_pressed() -> void:
	if not can_show():
		return
	ad_requested.emit()
