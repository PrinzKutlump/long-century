extends Control

const RAIL_WIDTH := 56.0
const STRIP_HEIGHT := 44.0
const MAP_FRACTION := 0.55
const MAX_SHEET_WIDTH := 420.0
const ENGLISH = preload("res://ui/strings.en.translation")
const FLAG = preload("res://ui/nation_flag.gd")
const ANDROID_LIFECYCLE = preload("res://app/android_lifecycle.gd")
const NO_MARGINS := {"left": 0, "top": 0, "right": 0, "bottom": 0}
const SPEED_VALUES := [1, 2, 3]
const CAMPAIGN_PAGES := {
	"dispatches": preload("res://ui/dispatch.gd"),
	"guide": preload("res://ui/guide.gd"),
	"news": preload("res://ui/news.gd"),
	"ledger": preload("res://ui/ledger_page.gd"),
}
const CAMPAIGN_PAGE_LABELS := {
	"dispatches": "GN_DISPATCHES",
	"guide": "GN_GUIDE",
	"news": "GN_CHRONICLE",
	"ledger": "GN_LEDGER",
}

@export var map_scene: PackedScene
@onready var sheet_host: VBoxContainer = $Sheet/Body/Scroll/SheetHost
var _campaign_view: Dictionary
var _campaign_page: Control
var _event_card: Control
var _elapsed := 0.0
var _speed_bar: HBoxContainer
var _pause_button: Button
var _speed_buttons: Dictionary = {}

signal campaign_choice_requested(option_id: String)


func _ready() -> void:
	TranslationServer.add_translation(ENGLISH)
	$Rail/Menu.text = tr("UI_MENU")
	$Sheet/Body/Close.text = tr("UI_CLOSE")
	$TopStrip/Gauges/DateLabel.text = tr("UI_DATE")
	$TopStrip/Gauges/TreasuryLabel.text = tr("UI_TREASURY")
	set_gauges(tr("UI_UNAVAILABLE"), tr("UI_UNAVAILABLE"))
	_build_speed_bar()
	$Rail/Menu.pressed.connect(_toggle_campaign_menu)
	$Sheet/Body/Close.pressed.connect(func(): set_sheet_open(false))
	resized.connect(_layout)
	_layout()
	if map_scene:
		$Map/Viewport.add_child(map_scene.instantiate())


func _process(delta: float) -> void:
	var host := get_node_or_null("/root/CampaignHost")
	if host == null:
		return
	_elapsed += delta
	clock_step_now(_elapsed)
	sync_clock_buttons()


func clock_step_now(seconds: float) -> Dictionary:
	var host := get_node_or_null("/root/CampaignHost")
	if host == null:
		return {"advanced": false, "card": false, "view": {}}
	var result: Dictionary = host.call("ClockStep", seconds)
	if bool(result.get("advanced", false)) or bool(result.get("card", false)):
		_elapsed = 0.0
		var view: Dictionary = result.get("view", {})
		set_campaign_view(view)
		if bool(result.get("card", false)):
			_show_campaign_decision()
	return result


func _build_speed_bar() -> void:
	_speed_bar = HBoxContainer.new()
	_speed_bar.name = "SpeedBar"
	_speed_bar.add_theme_constant_override("separation", 4)
	add_child(_speed_bar)
	_pause_button = _clock_button("Pause", tr("CLK_PAUSE"))
	_pause_button.toggle_mode = true
	_pause_button.pressed.connect(_toggle_clock_pause)
	var group := ButtonGroup.new()
	for speed: int in SPEED_VALUES:
		var button := _clock_button("Speed%d" % speed, tr("CLK_SPEED_%d" % speed))
		button.toggle_mode = true
		button.button_group = group
		button.pressed.connect(_set_clock_speed.bind(speed))
		_speed_buttons[speed] = button
	sync_clock_buttons()


func _clock_button(node_name: String, caption: String) -> Button:
	var button := Button.new()
	button.name = node_name
	button.text = caption
	button.custom_minimum_size = Vector2(48, 44)
	_speed_bar.add_child(button)
	return button


func _toggle_clock_pause() -> void:
	var host := get_node_or_null("/root/CampaignHost")
	if host == null:
		return
	var state: Dictionary = host.call("ClockState")
	if bool(state.get("paused", true)):
		host.call("ClockResume")
	else:
		host.call("ClockPause")
	sync_clock_buttons()


func _set_clock_speed(speed: int) -> void:
	var host := get_node_or_null("/root/CampaignHost")
	if host == null:
		return
	host.call("ClockSetSpeed", speed)
	sync_clock_buttons()


func sync_clock_buttons() -> void:
	if not is_instance_valid(_pause_button):
		return
	var host := get_node_or_null("/root/CampaignHost")
	if host == null:
		return
	var state: Dictionary = host.call("ClockState")
	_pause_button.button_pressed = bool(state.get("paused", true))
	var speed := int(state.get("speed", 1))
	for key: int in _speed_buttons:
		var button: Button = _speed_buttons[key]
		button.button_pressed = key == speed


func set_campaign_view(view: Dictionary) -> void:
	_campaign_view = view
	_set_flag()
	if is_instance_valid(_campaign_page) and _campaign_page.has_method("set_campaign_view"):
		_campaign_page.set_campaign_view(view)
	if is_instance_valid(_event_card) and _event_card.visible:
		_show_campaign_decision()


## The player's flag for the top bar, with the formed fallback of flagOf (src/flags.js:30).
func _set_flag() -> void:
	var nation: Variant = _campaign_view.get("nation", {})
	var tag := str(_campaign_view.get("country", ""))
	var formed := ""
	var raw_formed: Variant = _campaign_view.get("formed")
	if raw_formed != null:
		formed = str(raw_formed)
	if nation is Dictionary:
		tag = str(nation.get("tag", tag))
		var nation_formed: Variant = nation.get("formed")
		if nation_formed != null:
			formed = str(nation_formed)
	$TopStrip/Gauges/Flag.texture = FLAG.texture_for(tag, formed)


func _toggle_campaign_menu() -> void:
	if $Sheet.visible:
		set_sheet_open(false)
		return
	_clear_campaign_page()
	var menu := VBoxContainer.new()
	_campaign_page = menu
	sheet_host.add_child(menu)
	for page: String in CAMPAIGN_PAGES:
		var button := Button.new()
		button.text = tr(CAMPAIGN_PAGE_LABELS[page])
		button.custom_minimum_size.y = 44
		button.pressed.connect(open_campaign_page.bind(page))
		menu.add_child(button)
	set_sheet_open(true)


func open_campaign_page(page: String) -> void:
	if not CAMPAIGN_PAGES.has(page):
		return
	_clear_campaign_page()
	_campaign_page = CAMPAIGN_PAGES[page].new()
	sheet_host.add_child(_campaign_page)
	if _campaign_page.has_method("set_campaign_view"):
		_campaign_page.set_campaign_view(_campaign_view)
	if page == "guide":
		_campaign_page.show_coach("over", int(_campaign_view.get("month", 0)))
	elif page == "dispatches":
		_campaign_page.decision_requested.connect(_show_campaign_decision)
	set_sheet_open(true)


func _clear_campaign_page() -> void:
	if is_instance_valid(_campaign_page):
		sheet_host.remove_child(_campaign_page)
		_campaign_page.queue_free()
	_campaign_page = null


func _show_campaign_decision() -> void:
	if not is_instance_valid(_event_card):
		_event_card = preload("res://ui/event_card.gd").new()
		add_child(_event_card)
		_event_card.choice_confirmed.connect(func(option_id: String): campaign_choice_requested.emit(option_id))
	var decision: Variant = _campaign_view.get("decision")
	_event_card.show_decision(decision if decision is Dictionary else {})


func set_gauges(date_text: String, treasury_text: String) -> void:
	$TopStrip/Gauges/DateValue.text = date_text
	$TopStrip/Gauges/TreasuryValue.text = treasury_text


func set_sheet_open(is_open: bool) -> void:
	$Sheet.visible = is_open
	_layout()


func _layout() -> void:
	var margins := _safe_margins()
	var origin := Vector2(margins["left"], margins["top"])
	var inner := Vector2(
		maxf(0.0, size.x - margins["left"] - margins["right"]),
		maxf(0.0, size.y - margins["top"] - margins["bottom"]))
	var strip_height := maxf(STRIP_HEIGHT, $TopStrip.get_combined_minimum_size().y)
	var rail_width := maxf(RAIL_WIDTH, $Rail.get_combined_minimum_size().x)
	var body_height := maxf(0.0, inner.y - strip_height)
	var sheet_width := minf(MAX_SHEET_WIDTH, maxf(0.0, floorf(inner.x * (1.0 - MAP_FRACTION) - rail_width)))
	var visible_sheet_width := sheet_width if $Sheet.visible else 0.0
	$TopStrip.position = origin
	$TopStrip.size = Vector2(inner.x, strip_height)
	$Rail.position = origin + Vector2(0, strip_height)
	$Rail.size = Vector2(rail_width, $Rail.get_combined_minimum_size().y)
	$Map.position = origin + Vector2(rail_width, strip_height)
	$Map.size = Vector2(maxf(0.0, inner.x - rail_width - visible_sheet_width), body_height)
	$Sheet.position = origin + Vector2(inner.x - sheet_width, strip_height)
	$Sheet.size = Vector2(sheet_width, body_height)
	if is_instance_valid(_speed_bar):
		var bar_size := _speed_bar.get_combined_minimum_size()
		_speed_bar.size = bar_size
		_speed_bar.position = $Map.position + Vector2(8, maxf(0.0, $Map.size.y - bar_size.y - 8))


func _safe_margins() -> Dictionary:
	if not OS.has_feature("mobile"):
		return NO_MARGINS
	var window := DisplayServer.window_get_size()
	if window.x <= 0 or window.y <= 0:
		return NO_MARGINS
	var raw := ANDROID_LIFECYCLE.compute_safe_margins(window, DisplayServer.get_display_safe_area())
	var scale := size / Vector2(window)
	return {
		"left": roundi(raw["left"] * scale.x),
		"top": roundi(raw["top"] * scale.y),
		"right": roundi(raw["right"] * scale.x),
		"bottom": roundi(raw["bottom"] * scale.y),
	}
