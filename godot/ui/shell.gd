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
const PAGE_TABLE = preload("res://ui/shell_pages.gd")
const PROVINCE_SHEET = preload("res://ui/province_sheet.gd")
const SHELL_MENU = preload("res://ui/shell_menu.gd")
const AUDIO_MANAGER = preload("res://audio/audio_manager.gd")
const SHELL_CUES = preload("res://ui/shell_cues.gd")
const NOTICE_SECONDS := 4.0
const MONTH_KEYS := [
	"PLAY3_MONTH_1", "PLAY3_MONTH_2", "PLAY3_MONTH_3", "PLAY3_MONTH_4",
	"PLAY3_MONTH_5", "PLAY3_MONTH_6", "PLAY3_MONTH_7", "PLAY3_MONTH_8",
	"PLAY3_MONTH_9", "PLAY3_MONTH_10", "PLAY3_MONTH_11", "PLAY3_MONTH_12",
]

@export var map_scene: PackedScene
@onready var sheet_host: VBoxContainer = $Sheet/Body/Scroll/SheetHost
var _campaign_view: Dictionary
var _campaign_page: Control
var _event_card: Control
var _decision_button: Button
var _decision_set_aside := false
var _choice_error: Label
var _order_notice: Label
var _elapsed := 0.0
var _speed_bar: HBoxContainer
var _pause_button: Button
var _speed_buttons: Dictionary = {}
var _map: Node
var _province_page: Control
var _province_id := ""
var _menu: RefCounted
var _audio: Node
var _pending_cues: Dictionary = {}

signal campaign_choice_requested(option_id: String)

func _ready() -> void:
	TranslationServer.add_translation(ENGLISH)
	get_tree().node_added.connect(_on_tree_node_added)
	_bind_buttons(self)
	_audio = AUDIO_MANAGER.new()
	_audio.name = "AudioManager"
	add_child(_audio)
	_audio.call("set_level", AUDIO_MANAGER.LEVEL_MEDIUM)
	$Rail/Menu.text = tr("UI_MENU")
	$Sheet/Body/Close.text = tr("UI_CLOSE")
	$TopStrip/Gauges/DateLabel.text = tr("UI_DATE")
	$TopStrip/Gauges/TreasuryLabel.text = tr("UI_TREASURY")
	set_gauges(tr("UI_UNAVAILABLE"), tr("UI_UNAVAILABLE"))
	_build_speed_bar()
	_build_decision_button()
	$Rail/Menu.pressed.connect(_toggle_campaign_menu)
	$Sheet/Body/Close.pressed.connect(func(): set_sheet_open(false))
	resized.connect(_layout)
	_layout()
	_menu = SHELL_MENU.new(self)
	_menu.setup_lifecycle()
	if map_scene:
		_map = map_scene.instantiate()
		$Map/Viewport.add_child(_map)
		_map.province_selected.connect(_on_province_selected)

func _process(delta: float) -> void:
	_flush_cues()
	var host := get_node_or_null("/root/CampaignHost")
	if host == null:
		return
	_elapsed += delta
	# The month runs in the background, so a pinch or swipe carries on while it is worked out.
	var step: Dictionary = host.call("ClockPoll", _elapsed)
	if step.has("started"):
		_elapsed = 0.0
	else:
		_show_step(host, step)
	sync_clock_buttons()

func clock_step_now(seconds: float) -> Dictionary:
	var host := get_node_or_null("/root/CampaignHost")
	if host == null:
		return {"advanced": false, "card": false, "view": {}}
	var result: Dictionary = host.call("ClockStep", seconds)
	if bool(result.get("advanced", false)) or bool(result.get("card", false)):
		_elapsed = 0.0
	_show_step(host, result)
	return result

func _show_step(host: Node, result: Dictionary) -> void:
	if bool(result.get("advanced", false)) or bool(result.get("card", false)):
		if bool(result.get("advanced", false)) and int(host.call("ClockState").get("speed", 1)) == 1:
			request_cue("tick")
		var view: Dictionary = result.get("view", {})
		set_campaign_view(view)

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
	var previous_month: Variant = _campaign_view.get("month")
	var previous_treasury: Variant = _campaign_view.get("treasury")
	var previous_view := _campaign_view
	_campaign_view = view
	for cue_name: String in SHELL_CUES.war_cues(previous_view, view):
		request_cue(cue_name)
	_set_flag()
	_set_gauges(previous_month, previous_treasury)
	if is_instance_valid(_campaign_page):
		_give_campaign_view(_campaign_page)
	if is_instance_valid(_map) and _map.has_method("set_campaign_view"):
		_map.call("set_campaign_view", view)
	_refresh_province()
	if _has_pending_decision():
		if (is_instance_valid(_event_card) and _event_card.visible) or not _decision_set_aside:
			_show_campaign_decision()
		else:
			_set_decision_button(true)
	else:
		_decision_set_aside = false
		_set_decision_button(false)
		if is_instance_valid(_event_card):
			_event_card.hide()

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
	for page: String in PAGE_TABLE.ORDER:
		var button := Button.new()
		button.text = tr(PAGE_TABLE.PAGES[page]["label"])
		button.custom_minimum_size.y = 44
		button.pressed.connect(open_campaign_page.bind(page))
		menu.add_child(button)
	menu.add_child(_menu.menu_button("UI_SAVE", _menu.open_save_menu))
	menu.add_child(_menu.menu_button("UI_SETTINGS", _menu.open_settings_page))
	menu.add_child(_menu.menu_button("UI_MAIN_MENU", _menu.go_main_menu))
	set_sheet_open(true)


func open_campaign_page(page: String) -> void:
	if not PAGE_TABLE.PAGES.has(page):
		return
	_clear_campaign_page()
	var entry: Dictionary = PAGE_TABLE.PAGES[page]
	_campaign_page = entry["script"].new()
	sheet_host.add_child(_campaign_page)
	_wire_campaign_page(_campaign_page, str(entry["wire"]))
	_give_campaign_view(_campaign_page)
	if page == "guide":
		_campaign_page.show_coach("over", int(_campaign_view.get("month", 0)))
	elif page == "dispatches":
		_campaign_page.decision_requested.connect(_show_campaign_decision)
	if _campaign_page.has_signal("page_requested"):
		_campaign_page.page_requested.connect(open_campaign_page)
	if _campaign_page.has_signal("works_requested"):
		_campaign_page.works_requested.connect(open_campaign_page.bind("works"))
	set_sheet_open(true)

## PLAY2c: gives a page the orders it needs; every order goes through the campaign host.
func _wire_campaign_page(page: Control, wire: String) -> void:
	var order := Callable(self, "_issue_order")
	match wire:
		"prop":
			page.set("exec_command", order)
		"one":
			page.call("configure", order)
		"two":
			page.call("configure", Callable(), order)

func _give_campaign_view(page: Control) -> void:
	if page.has_method("show_campaign"):
		page.call("show_campaign", _campaign_view)
	elif page.has_method("set_campaign_view"):
		page.call("set_campaign_view", _campaign_view)

## PLAY2c: runs one order and returns the host's result. A success refreshes every open
## page next frame; a refusal shows its reason on the sheet for a few seconds.
func _issue_order(order: Dictionary) -> Dictionary:
	var host := get_node_or_null("/root/CampaignHost")
	if host == null:
		_show_order_notice(tr("PLAY2C_NO_CAMPAIGN"))
		return {"ok": false}
	var result: Dictionary = host.call("ApplyOrder", order)
	var view: Dictionary = result.get("view", {})
	if bool(result.get("ok", false)):
		request_cue("seal")
		if not view.is_empty():
			set_campaign_view.call_deferred(view)
	else:
		var reason := str(result.get("txt", result.get("why", "")))
		_show_order_notice(reason if reason != "" else tr("PLAY2C_ORDER_REFUSED"))
	return result

func _show_order_notice(text: String) -> void:
	if not is_instance_valid(_order_notice):
		_order_notice = Label.new()
		_order_notice.name = "OrderNotice"
		_order_notice.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		_order_notice.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		_order_notice.mouse_filter = Control.MOUSE_FILTER_IGNORE
		_order_notice.anchor_right = 1.0
		_order_notice.offset_left = 8
		_order_notice.offset_right = -8
		_order_notice.offset_top = 84
		_order_notice.offset_bottom = 116
		add_child(_order_notice)
	_order_notice.text = text
	_order_notice.visible = true
	get_tree().create_timer(NOTICE_SECONDS).timeout.connect(_hide_order_notice)

func _hide_order_notice() -> void:
	if is_instance_valid(_order_notice):
		_order_notice.visible = false

func _clear_campaign_page() -> void:
	if is_instance_valid(_campaign_page):
		sheet_host.remove_child(_campaign_page)
		_campaign_page.queue_free()
	_campaign_page = null
	_clear_province()

## PLAY5c: a tap on a land shape opens its province; sea or an unknown shape closes an open province.
func _on_province_selected(id: int) -> void:
	var province := ""
	if is_instance_valid(_map) and _map.has_method("sim_province_at"):
		province = str(_map.call("sim_province_at", id))
	if province.is_empty():
		if is_instance_valid(_province_page):
			_clear_province()
			set_sheet_open(false)
		return
	_show_province(province)

func _show_province(province: String) -> void:
	_clear_campaign_page()
	_province_id = province
	_province_page = PROVINCE_SHEET.new()
	_province_page.name = "Province"
	sheet_host.add_child(_province_page)
	_province_page.build_requested.connect(_open_build_for)
	if not _province_page.call("show_province", _campaign_view, _province_id):
		_clear_province()
		set_sheet_open(false)
		return
	set_sheet_open(true)

## PLAY5c: a month passed while a province is open; refresh it in place, or close it if it is gone.
func _refresh_province() -> void:
	if not is_instance_valid(_province_page):
		return
	if not _province_page.call("show_province", _campaign_view, _province_id):
		_clear_province()
		set_sheet_open(false)

func _clear_province() -> void:
	if is_instance_valid(_province_page):
		sheet_host.remove_child(_province_page)
		_province_page.queue_free()
	_province_page = null
	_province_id = ""

## PLAY5c: Build here opens the build page with this province selected.
func _open_build_for(province: String) -> void:
	if province.is_empty():
		return
	open_campaign_page("build")
	if is_instance_valid(_campaign_page):
		_campaign_page.call("toggle_province", province)

func _show_campaign_decision() -> void:
	_hide_choice_error()
	_set_decision_button(false)
	if not is_instance_valid(_event_card):
		_event_card = preload("res://ui/event_card.gd").new()
		add_child(_event_card)
		_event_card.choice_confirmed.connect(_on_choice_confirmed)
		_event_card.set_aside.connect(_on_decision_set_aside)
	var was_showing := _event_card.visible
	var decision: Variant = _campaign_view.get("decision")
	_event_card.show_decision(decision if decision is Dictionary else {})
	if not was_showing and _event_card.visible:
		request_cue("bell")

func _on_choice_confirmed(option_id: String) -> void:
	campaign_choice_requested.emit(option_id)
	var host := get_node_or_null("/root/CampaignHost")
	if host == null:
		return
	var result: Dictionary = host.call("ChooseCard", option_id)
	if not bool(result.get("ok", false)):
		_show_choice_error()
		return
	_hide_choice_error()
	request_cue("seal")
	if is_instance_valid(_event_card):
		_event_card.hide()
	_decision_set_aside = false
	_set_decision_button(false)
	var view: Dictionary = result.get("view", {})
	if not view.is_empty():
		set_campaign_view(view)

## PLAY7 (#2088): one cue per frame; the most important pending cue plays in _process.
func request_cue(cue_name: String) -> void:
	_pending_cues[cue_name] = true


func _flush_cues() -> void:
	if _pending_cues.is_empty():
		return
	var cue_name := SHELL_CUES.pick(_pending_cues)
	_pending_cues.clear()
	if cue_name != "" and is_instance_valid(_audio):
		_audio.call("play_cue", cue_name)


func _on_tree_node_added(node: Node) -> void:
	if node is BaseButton and is_ancestor_of(node):
		(node as BaseButton).pressed.connect(request_cue.bind("tap"))


func _bind_buttons(root_node: Node) -> void:
	for child: Node in root_node.get_children():
		if child is BaseButton:
			(child as BaseButton).pressed.connect(request_cue.bind("tap"))
		_bind_buttons(child)


func _on_decision_set_aside() -> void:
	if _has_pending_decision():
		_decision_set_aside = true
		_set_decision_button(true)

func _open_waiting_decision() -> void:
	_decision_set_aside = false
	_set_decision_button(false)
	if _has_pending_decision():
		_show_campaign_decision()

func _has_pending_decision() -> bool:
	var decision: Variant = _campaign_view.get("decision")
	return decision is Dictionary and not (decision as Dictionary).is_empty()

func _build_decision_button() -> void:
	_decision_button = Button.new()
	_decision_button.name = "DecisionWaiting"
	_decision_button.text = tr("PLAY3_DECISION_WAITING")
	_decision_button.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_decision_button.custom_minimum_size = Vector2(48, 44)
	_decision_button.visible = false
	_decision_button.pressed.connect(_open_waiting_decision)
	$Rail.add_child(_decision_button)

func _set_decision_button(is_shown: bool) -> void:
	if is_instance_valid(_decision_button):
		_decision_button.visible = is_shown

func _show_choice_error() -> void:
	if not is_instance_valid(_choice_error):
		_choice_error = Label.new()
		_choice_error.name = "ChoiceUnavailable"
		_choice_error.text = tr("PLAY3_CHOICE_UNAVAILABLE")
		_choice_error.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		_choice_error.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		_choice_error.mouse_filter = Control.MOUSE_FILTER_IGNORE
		_choice_error.anchor_right = 1.0
		_choice_error.offset_left = 8
		_choice_error.offset_right = -8
		_choice_error.offset_top = 48
		_choice_error.offset_bottom = 80
		add_child(_choice_error)
	_choice_error.visible = true

func _hide_choice_error() -> void:
	if is_instance_valid(_choice_error):
		_choice_error.visible = false

func _set_gauges(previous_month: Variant, previous_treasury: Variant) -> void:
	var month := int(_campaign_view.get("month", 0))
	var treasury := float(_campaign_view.get("treasury", 0.0))
	var date_text := "%s %d" % [tr(MONTH_KEYS[posmod(month, 12)]), 1836 + floori(month / 12.0)]
	var treasury_text := _pounds_text(treasury)
	if previous_month != null and previous_treasury != null and int(previous_month) == month - 1:
		var change := roundi(treasury) - roundi(float(previous_treasury))
		var sign_text := "+" if change >= 0 else "-"
		treasury_text += " (%s%s)" % [sign_text, _group_digits(str(absi(change)))]
	set_gauges(date_text, treasury_text)

func _pounds_text(amount: float) -> String:
	var pounds := roundi(amount)
	var sign_text := "-" if pounds < 0 else ""
	return sign_text + str(tr("GN_FIGURE_MONEY")) % _group_digits(str(absi(pounds)))

func _group_digits(digits: String) -> String:
	var grouped := ""
	var count := digits.length()
	for index in count:
		if index > 0 and (count - index) % 3 == 0:
			grouped += ","
		grouped += digits[index]
	return grouped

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


func _notification(what: int) -> void:
	if what == NOTIFICATION_WM_CLOSE_REQUEST:
		get_tree().quit()
