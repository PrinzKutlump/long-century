extends Control

const RAIL_WIDTH := 56.0
const MAP_FRACTION := 0.55
const PARCHMENT = preload("res://ui/parchment.gd")
const CHROME = preload("res://ui/chrome.gd")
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
var _speed_bar: Control
var _pause_button: Button
var _speed_buttons: Dictionary = {}
var _map: Node
var _province_page: Control
var _province_id := ""
var _menu: RefCounted
var _audio: Node
var _pending_cues: Dictionary = {}
var _chrome: RefCounted

signal campaign_choice_requested(option_id: String)

func _ready() -> void:
	TranslationServer.add_translation(ENGLISH)
	get_tree().node_added.connect(_on_tree_node_added)
	_bind_buttons(self)
	_audio = AUDIO_MANAGER.new()
	_audio.name = "AudioManager"
	add_child(_audio)
	_audio.call("set_level", AUDIO_MANAGER.LEVEL_MEDIUM)
	$Sheet/Body/Close.text = tr("UI_CLOSE")
	_chrome = CHROME.new(self)
	_chrome.more_button.pressed.connect(_toggle_campaign_menu)
	_chrome.gear_button.pressed.connect(func(): _menu.open_settings_page())
	_chrome.end_button.pressed.connect(end_month)
	set_gauges(tr("UI_UNAVAILABLE"), tr("UI_UNAVAILABLE"))
	_build_speed_bar()
	_build_decision_button()
	$Sheet.draw.connect(_draw_sheet_paper)
	$Sheet/Body.add_theme_constant_override("separation", 0)
	$Sheet/Body/Scroll.scroll_deadzone = 10
	$Sheet/Body/Scroll.vertical_scroll_mode = ScrollContainer.SCROLL_MODE_SHOW_NEVER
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
		# An open card can report itself again; redrawing then would replace a button under the finger.
		if bool(result.get("advanced", false)) or view != _campaign_view:
			set_campaign_view(view)


## The old header had one "»" button; the three speeds drop under it while time runs.
func _build_speed_bar() -> void:
	_speed_bar = Control.new()
	_speed_bar.name = "SpeedBar"
	add_child(_speed_bar)
	_pause_button = _clock_button("Pause", "»", Vector2.ZERO)
	_pause_button.toggle_mode = true
	_pause_button.pressed.connect(_toggle_clock_pause)
	var group := ButtonGroup.new()
	for speed: int in SPEED_VALUES:
		var at := Vector2((speed - 3) * 48, 50)
		var button := _clock_button("Speed%d" % speed, tr("CLK_SPEED_%d" % speed), at)
		button.toggle_mode = true
		button.button_group = group
		button.pressed.connect(_set_clock_speed.bind(speed))
		_speed_buttons[speed] = button
	sync_clock_buttons()

func _clock_button(node_name: String, caption: String, at: Vector2) -> Button:
	var button := Button.new()
	button.name = node_name
	button.text = caption
	button.position = at
	button.size = Vector2(44, 44)
	button.add_theme_font_override("font", PARCHMENT.BOLD)
	button.add_theme_font_size_override("font_size", 19 if node_name == "Pause" else 14)
	var round_look := PARCHMENT.box(Color("#FAF3E1"), Color(PARCHMENT.LINE2, 0.75), 999, 1, 4)
	var on_look := PARCHMENT.box(PARCHMENT.PANEL2, PARCHMENT.RED, 999, 1, 4)
	PARCHMENT.style_button(button, round_look, PARCHMENT.INK, on_look if node_name != "Pause" else round_look)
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
	var paused := bool(state.get("paused", true))
	_pause_button.button_pressed = paused
	_pause_button.text = "»" if paused else "II"
	for key: int in _speed_buttons:
		(_speed_buttons[key] as Button).visible = not paused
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
		_chrome.frame_capital.call_deferred(view)
	_chrome.announce(view, $TopStrip/Gauges/DateValue.text)
	_refresh_province()
	_layout()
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

## The old "More" sheet: every page and the game menu as a grid of tiles.
func _toggle_campaign_menu() -> void:
	if $Sheet.visible:
		set_sheet_open(false)
		return
	_clear_campaign_page()
	var menu := GridContainer.new()
	menu.columns = 4
	menu.add_theme_constant_override("h_separation", 8)
	menu.add_theme_constant_override("v_separation", 8)
	_campaign_page = menu
	sheet_host.add_child(menu)
	for page: String in PAGE_TABLE.ORDER:
		var button: Button = _menu.menu_button(PAGE_TABLE.PAGES[page]["label"], open_campaign_page.bind(page))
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
	_campaign_page.set_meta("page", page)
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
	$Sheet/Body/Scroll.scroll_vertical = 0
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
		_order_notice.add_theme_stylebox_override("normal", PARCHMENT.box(PARCHMENT.PANEL, PARCHMENT.RED, 6))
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

## The red button: one month now. An open card must be answered first.
func end_month() -> void:
	if _has_pending_decision():
		_decision_set_aside = false
		_show_campaign_decision()
		return
	var host := get_node_or_null("/root/CampaignHost")
	if host == null:
		return
	var result: Dictionary = host.call("EndMonth")
	_elapsed = 0.0
	var view: Dictionary = result.get("view", {})
	if not view.is_empty():
		request_cue("tick")
		set_campaign_view(view)

func _build_decision_button() -> void:
	_decision_button = Button.new()
	_decision_button.name = "DecisionWaiting"
	_decision_button.text = tr("PLAY3_DECISION_WAITING")
	PARCHMENT.style_button(_decision_button, PARCHMENT.red_box(), PARCHMENT.CREAM)
	_decision_button.size = Vector2(170, 44)
	_decision_button.visible = false
	_decision_button.pressed.connect(_open_waiting_decision)
	add_child(_decision_button)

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
		treasury_text += " (%s%s)" % [sign_text, _pounds_text(absi(change)).trim_prefix("£")]
	set_gauges(date_text, treasury_text)

func _pounds_text(amount: float) -> String:
	return _chrome.money_text(amount)

func set_gauges(date_text: String, treasury_text: String) -> void:
	$TopStrip/Gauges/DateValue.text = date_text
	$TopStrip/Gauges/TreasuryValue.text = treasury_text

func set_sheet_open(is_open: bool) -> void:
	$Sheet.visible = is_open
	if is_open and is_instance_valid(_chrome):
		_chrome.close_stats()
	_layout()

## Old landscape frame: top bar at the right, icon rail at the left, pages over the whole map,
## the province panel on the right.
func _layout() -> void:
	if _chrome == null:
		return
	var margins := _safe_margins()
	var origin := Vector2(margins["left"], margins["top"])
	var inner := Vector2(
		maxf(0.0, size.x - margins["left"] - margins["right"]),
		maxf(0.0, size.y - margins["top"] - margins["bottom"]))
	var top: float = CHROME.TOP_HEIGHT
	var is_page: bool = $Sheet.visible and not is_instance_valid(_province_page)
	var is_panel: bool = $Sheet.visible and is_instance_valid(_province_page)
	var bar_width: float = _chrome.layout_top(is_page, _speed_bar)
	$TopStrip.position = origin + Vector2(inner.x - bar_width, 0)
	$TopStrip.size = Vector2(bar_width, top)
	if is_instance_valid(_speed_bar):
		_speed_bar.position = _chrome.speed_slot(is_page)
		_speed_bar.size = Vector2(44, 44)
	var rail_y := maxf(top + 1.0, floorf((inner.y - CHROME.RAIL_HEIGHT) / 2.0))
	$Rail.position = origin + Vector2(CHROME.RAIL_X, rail_y)
	$Rail.size = Vector2(48, CHROME.RAIL_HEIGHT)
	var panel_width := minf(MAX_SHEET_WIDTH, maxf(0.0, floorf(inner.x * (1.0 - MAP_FRACTION) - RAIL_WIDTH) - 4))
	$Map.position = origin + Vector2(RAIL_WIDTH, top)
	$Map.size = Vector2(maxf(0.0, inner.x - RAIL_WIDTH - (panel_width + 4 if is_panel else 0.0)), inner.y - top)
	_chrome.ticker.visible = is_page
	_chrome.ticker.position = origin + Vector2(RAIL_WIDTH, top)
	_chrome.ticker.size = Vector2(inner.x - RAIL_WIDTH, CHROME.TICKER_HEIGHT)
	if is_panel:
		$Sheet.position = origin + Vector2(inner.x - panel_width - 4, top + 4)
		$Sheet.size = Vector2(panel_width, inner.y - top - 8)
	else:
		var below: float = top + CHROME.TICKER_HEIGHT
		$Sheet.position = origin + Vector2(RAIL_WIDTH, below)
		$Sheet.size = Vector2(inner.x - RAIL_WIDTH, inner.y - below)
	_style_sheet(is_panel)
	$Sheet/Body/Close.visible = is_panel or (is_instance_valid(_campaign_page) and _campaign_page is GridContainer)
	_chrome.map_buttons.visible = not is_page and _map != null
	_chrome.map_buttons.position = Vector2($Map.position.x + $Map.size.x - 52, origin.y + 52)
	_chrome.map_buttons.size = Vector2(44, 274)
	if is_page or is_panel:
		_chrome.toast.visible = false
	_chrome.toast.position = Vector2($Map.position.x + $Map.size.x - 290, origin.y + 50)
	if is_instance_valid(_decision_button):
		_decision_button.position = Vector2($Map.position.x + 8, $Map.position.y + $Map.size.y - 52)
	var page := str(_campaign_page.get_meta("page", "")) if is_instance_valid(_campaign_page) else ""
	_chrome.highlight(page if is_page else "")

func _style_sheet(is_panel: bool) -> void:
	var look: StyleBoxFlat
	if is_panel:
		look = PARCHMENT.box(PARCHMENT.PANEL, PARCHMENT.LINE2, 12, 1, 10)
		look.border_width_left = 3
		PARCHMENT.padded(look, 10, 6)
	else:
		look = PARCHMENT.box(PARCHMENT.BG)
		PARCHMENT.padded(look, 10, 0)
	$Sheet.add_theme_stylebox_override("panel", look)

func _draw_sheet_paper() -> void:
	$Sheet.draw_texture_rect(PARCHMENT.PAPER, Rect2(Vector2.ZERO, $Sheet.size), true)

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
