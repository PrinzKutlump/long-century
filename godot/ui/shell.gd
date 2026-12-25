extends Control

const T = preload("res://ui/kit/tokens.gd")
const NIGHT_THEME = preload("res://ui/kit/theme.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const ICON = preload("res://ui/kit/icon.gd")
const HUD = preload("res://ui/kit/hud.gd")
const SAMPLE = preload("res://ui/kit/sample.gd")
const UNREAD = preload("res://ui/kit/unread.gd")
const TIME_BAR = preload("res://ui/kit/time_bar.gd")
const STOP_NOTICE = preload("res://ui/kit/stop_notice.gd")
const WAR_SCENE = preload("res://ui/war/war_scene.gd")
const ENGLISH = preload("res://ui/strings.en.translation")
const FLAG = preload("res://ui/nation_flag.gd")
const ANDROID_LIFECYCLE = preload("res://app/android_lifecycle.gd")
const NO_MARGINS := {"left": 0, "top": 0, "right": 0, "bottom": 0}
const PAGE_TABLE = preload("res://ui/shell_pages.gd")
const PROVINCE_SHEET = preload("res://ui/province_sheet.gd")
const SHELL_MENU = preload("res://ui/shell_menu.gd")
const AUDIO_MANAGER = preload("res://audio/audio_manager.gd")
const SHELL_CUES = preload("res://ui/shell_cues.gd")
const FIRST_STEPS = preload("res://ui/first_steps.gd")
const ENDING_PAGE = preload("res://ui/ending_page.gd")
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
var _stop_notice: PanelContainer
var _map: Node
var _war: Control
var _province_page: Control
var _province_id := ""
var _menu: RefCounted
var _audio: Node
var _pending_cues: Dictionary = {}
var _hud: HBoxContainer
var _group := ""  # the lit rail item
var _sample: Control
var _unread: Label
var _guide: Control
var _ending_page: Control

signal campaign_choice_requested(option_id: String)

func _ready() -> void:
	TranslationServer.add_translation(ENGLISH)
	theme = NIGHT_THEME.build(theme.default_font_size if theme != null else T.SIZE_BODY)
	_build_chrome()
	get_tree().node_added.connect(_on_tree_node_added)
	_bind_buttons(self)
	_audio = AUDIO_MANAGER.new()
	_audio.name = "AudioManager"
	add_child(_audio)
	_audio.call("set_level", AUDIO_MANAGER.LEVEL_MEDIUM)
	_speed_bar = TIME_BAR.new()
	_speed_bar.build()
	add_child(_speed_bar)
	add_child(_speed_bar.tag)
	_speed_bar.sync()
	_stop_notice = STOP_NOTICE.new()
	_stop_notice.build(_speed_bar)
	add_child(_stop_notice)
	_build_decision_button()
	$Rail.picked.connect(_on_rail_picked)
	$Sheet.close_requested.connect(func(): set_sheet_open(false))
	resized.connect(_layout)
	_layout()
	_menu = SHELL_MENU.new(self)
	_menu.setup_lifecycle()
	_guide = FIRST_STEPS.new()
	_guide.setup(self)
	add_child(_guide)
	if map_scene:
		_map = map_scene.instantiate()
		$Map/Viewport.add_child(_map)
		_map.province_selected.connect(_on_province_selected)
		if _map.has_signal("province_held"):  # long press starts building there
			_map.province_held.connect(func(id: int): _open_build_for(str(_map.call("sim_province_at", id))))
	_war = WAR_SCENE.new()
	_war.attach(self)
	if is_instance_valid(_map):  # without a map (screen tests) a war keeps the plain notice
		_stop_notice.war_declared.connect(_war.declare)
	move_child(_guide, -1)
	_ending_page = ENDING_PAGE.new()
	_ending_page.setup(self)
	add_child(_ending_page)
	_layout()

## The chip, the rail and the two round buttons at the top right.
func _build_chrome() -> void:
	_hud = $TopStrip/Gauges
	_hud.set_script(HUD)
	_hud.build()
	$TopStrip/Open.pressed.connect(_on_chip_pressed)
	$Rail.build()
	ICON.on($TopRight/Menu, "settings")
	_unread = UNREAD.new()
	$TopRight/Menu.add_child(_unread)
	$TopRight/Menu.pressed.connect(_open_by_finger.bind(_toggle_campaign_menu))

## The flag centres the map on the capital; the rest of the chip opens the nation.
func _on_chip_pressed() -> void:
	var flag := $TopStrip/Gauges/Flag as Control
	var on_flag: bool = $TopStrip/Open.get_global_mouse_position().x <= flag.get_global_rect().end.x + T.GAP
	if on_flag and is_instance_valid(_map) and _map.has_method("focus_capital"):
		_map.call("focus_capital")
		return
	_open_by_finger(open_campaign_page.bind("nat"))

## A rail item opens its first page; pressing the lit one closes the panel.
func _on_rail_picked(group: String) -> void:
	if $Sheet.visible and _group == group:
		set_sheet_open(false)
		return
	_open_by_finger(open_campaign_page.bind(PAGE_TABLE.GROUPS[group][0]))

## A panel opened by a tap on the chip, rail or top buttons slides in from the right.
func _open_by_finger(open: Callable) -> void:
	var was_open: bool = $Sheet.visible
	open.call()
	if not was_open and $Sheet.visible:
		$Sheet.slide_in($Sheet.position)

func _process(delta: float) -> void:
	_flush_cues()
	_refresh_stop_notice()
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
	if bool(result.get("failed", false)):
		_ending_page.show_failed()
	if bool(result.get("advanced", false)) or bool(result.get("card", false)):
		if bool(result.get("advanced", false)) and int(host.call("ClockState").get("speed", 1)) == 1:
			request_cue("tick")
		var view: Dictionary = result.get("view", {})
		# An open card reports itself every frame; redrawing then would replace a button under the finger.
		if bool(result.get("advanced", false)) or view != _campaign_view:
			set_campaign_view(view)

## The notice sits at the foot of the visible map, above the waiting-decision button.
func _refresh_stop_notice() -> void:
	var left: float = $Rail.position.x + $Rail.size.x + T.EDGE
	var bottom: float = size.y - _safe_margins()["bottom"] - T.EDGE
	if is_instance_valid(_decision_button) and _decision_button.visible:
		bottom = _decision_button.position.y - T.EDGE
	var right: float = size.x - _safe_margins()["right"] - T.EDGE
	var card: bool = is_instance_valid(_event_card) and _event_card.visible
	_war.refresh($Sheet.visible or card)
	_stop_notice.refresh(Rect2(left, 0.0, right - left, bottom), $Sheet.visible or _war.active())

func sync_clock_buttons() -> void:
	if is_instance_valid(_speed_bar):
		_speed_bar.sync()

func set_campaign_view(view: Dictionary) -> void:
	var previous_month: Variant = _campaign_view.get("month")
	var previous_treasury: Variant = _campaign_view.get("treasury")
	var previous_view := _campaign_view
	_campaign_view = view
	_unread.count_in(view, previous_view.is_empty())
	for cue_name: String in SHELL_CUES.war_cues(previous_view, view):
		request_cue(cue_name)
	_set_flag()
	_set_gauges(previous_month, previous_treasury)
	_stop_notice.watch(view)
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
	_ending_page.show_view(view)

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
	$Sheet.reset(tr("UI_MENU"))
	for page: String in PAGE_TABLE.MENU:
		var caption := tr(PAGE_TABLE.PAGES[page]["label"])
		if page == "news" and _unread.total > 0:
			caption = "%s (%d)" % [caption, _unread.total]
		var button := PARTS.button(caption)
		button.pressed.connect(open_campaign_page.bind(page))
		menu.add_child(button)
	menu.add_child(_menu.menu_button("UI_SAVE", _menu.open_save_menu))
	menu.add_child(_menu.menu_button("UI_SETTINGS", _menu.open_settings_page))
	menu.add_child(_menu.menu_button("UI_MAIN_MENU", _menu.go_main_menu))
	if OS.is_debug_build():
		menu.add_child(_menu.menu_button("UI_PARTS_SAMPLE", _open_sample))
	set_sheet_open(true)


func open_campaign_page(page: String) -> void:
	if not PAGE_TABLE.PAGES.has(page):
		return
	_clear_campaign_page()
	var entry: Dictionary = PAGE_TABLE.PAGES[page]
	$Sheet.reset(tr(entry["label"]))
	_light(PAGE_TABLE.group_of(page))
	if PAGE_TABLE.GROUPS.get(_group, []).size() > 1:
		var items: Array = []
		for id: String in PAGE_TABLE.GROUPS[_group]:
			items.append([id, tr(PAGE_TABLE.PAGES[id]["tab"]), "Tab_" + id])
		$Sheet.add_tabs(items, page).selected.connect(open_campaign_page)
	_campaign_page = entry["script"].new()
	sheet_host.add_child(_campaign_page)
	_wire_campaign_page(_campaign_page, str(entry["wire"]))
	if _campaign_page.has_method("attach_map") and is_instance_valid(_map):
		_campaign_page.call("attach_map", _map)
	_give_campaign_view(_campaign_page)
	$Sheet.pin(_campaign_page)
	if page in ["dispatches", "news"]:
		_unread.count_in(_campaign_view, true)
	if page == "guide":
		_campaign_page.show_coach("over", int(_campaign_view.get("month", 0)))
	if _campaign_page.has_signal("decision_requested"):
		_campaign_page.decision_requested.connect(_show_campaign_decision)
	if _campaign_page.has_signal("page_requested"):
		_campaign_page.page_requested.connect(open_campaign_page)
	if _campaign_page.has_signal("tips_reset"):
		_campaign_page.tips_reset.connect(_guide.reload)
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
		_guide.order_done(order)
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
	_light("")
	_clear_province()

func _light(group: String) -> void:
	_group = group
	$Rail.select(group)
	if is_instance_valid(_map) and _map.has_method("set_buildings_shown"):
		_map.call("set_buildings_shown", group == "economy")  # houses and rails belong to the Economy pages

func _open_sample() -> void:
	set_sheet_open(false)
	if not is_instance_valid(_sample):
		_sample = SAMPLE.new()
		add_child(_sample)
	_sample.show()

## PLAY5c: a tap on a land shape opens its province; sea or an unknown shape closes an open province.
func _on_province_selected(id: int) -> void:
	var province := ""
	if is_instance_valid(_map) and _map.has_method("sim_province_at"):
		province = str(_map.call("sim_province_at", id))
	if _page_takes_map_taps():  # choosing provinces on the map keeps the page open
		if not province.is_empty():
			_campaign_page.call("map_tapped", province)
		return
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
	$Sheet.reset(tr("UI_PROVINCE"))
	sheet_host.add_child(_province_page)
	_province_page.build_requested.connect(_open_build_for)
	if not _province_page.call("show_province", _campaign_view, _province_id):
		_clear_province()
		set_sheet_open(false)
		return
	set_sheet_open(true)

func _page_takes_map_taps() -> bool:
	return $Sheet.visible and is_instance_valid(_campaign_page) and _campaign_page.has_method("map_tapped")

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
	if _page_takes_map_taps():
		_campaign_page.call("map_tapped", province)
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
	if node is BaseButton and is_ancestor_of(node) and not (node as BaseButton).pressed.is_connected(request_cue):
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
	_decision_button.theme_type_variation = "Primary"
	_decision_button.custom_minimum_size = Vector2(T.TOUCH, T.TOUCH)
	_decision_button.visible = false
	_decision_button.pressed.connect(_open_waiting_decision)
	add_child(_decision_button)

func _set_decision_button(is_shown: bool) -> void:
	if is_instance_valid(_decision_button):
		_decision_button.visible = is_shown
		_layout()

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
	var has_change := previous_month != null and previous_treasury != null and int(previous_month) == month - 1
	var change := float(roundi(treasury) - roundi(float(previous_treasury))) if has_change else 0.0
	_hud.set_values(date_text, PARTS.money(treasury), change, has_change)
	_hud.set_totals(_campaign_view)
	var rank := 0
	var ledger: Array = _campaign_view.get("ledger", [])
	for index in ledger.size():
		var row: Variant = ledger[index]
		if row is Dictionary and str(row.get("tag", "")) == str(_campaign_view.get("country", "")):
			rank = int(row.get("rank", index + 1))
	_hud.set_rank(tr("UI_RANK"), str(rank) if rank > 0 else "")

func set_sheet_open(is_open: bool) -> void:
	$Sheet.visible = is_open
	if not is_open:
		_light("")
	if is_instance_valid(_speed_bar):
		_speed_bar.hold(is_open)
	_layout()

## The map fills the screen; the chip, rail, buttons and panel float over it.
func _layout() -> void:
	var margins := _safe_margins()
	var origin := Vector2(margins["left"], margins["top"])
	var inner := Vector2(
		maxf(0.0, size.x - margins["left"] - margins["right"]),
		maxf(0.0, size.y - margins["top"] - margins["bottom"]))
	$Map.position = Vector2.ZERO
	$Map.size = size
	var panel_width := minf(T.PANEL_W, floorf(inner.x * T.PANEL_SHARE - T.EDGE))
	$TopStrip.position = origin + T.CHIP.position
	$TopStrip.size = Vector2(minf(T.CHIP.size.x, inner.x - panel_width - 3.0 * T.EDGE), T.CHIP.size.y)
	var rail_top := origin.y + T.RAIL_AT.y
	$Rail.fit(origin.y + inner.y - rail_top - T.EDGE)
	$Rail.position = Vector2(origin.x + T.RAIL_AT.x, rail_top)
	$Rail.size = $Rail.get_combined_minimum_size()
	var open: bool = $Sheet.visible
	$Sheet.size = Vector2(panel_width, inner.y - T.EDGE * 2.0)
	$Sheet.settle(origin + Vector2(inner.x - panel_width - T.EDGE, T.EDGE))
	var top_right: Vector2 = $TopRight.get_combined_minimum_size()
	$TopRight.visible = not open
	$TopRight.size = top_right
	$TopRight.position = origin + Vector2(inner.x - top_right.x - T.EDGE, T.EDGE)
	var left := T.RAIL_AT.x + T.RAIL_ITEM.x + T.EDGE
	if is_instance_valid(_speed_bar):
		var bar_size := _speed_bar.get_combined_minimum_size()
		_speed_bar.size = bar_size
		var top := origin.y + T.EDGE
		var menu_left: float = $TopRight.position.x
		_speed_bar.position = Vector2(menu_left - T.EDGE - bar_size.x, top)
		var tag: Control = _speed_bar.tag
		tag.size = tag.get_combined_minimum_size().max(Vector2(0.0, T.TOUCH))
		tag.position = Vector2($Sheet.position.x - T.EDGE - tag.size.x, top)
		if tag.position.x < $TopStrip.get_rect().end.x + T.EDGE:  # small screen: under the top box
			tag.position.y = $TopStrip.get_rect().end.y + T.EDGE
	if is_instance_valid(_decision_button):
		_decision_button.size = Vector2(minf(300.0, inner.x - panel_width - left - 16.0), T.TOUCH)
		_decision_button.position = origin + Vector2(left, inner.y - T.TOUCH - T.EDGE)
	if is_instance_valid(_map) and _map.has_method("set_view_insets"):
		_map.call("set_view_insets", origin.x + left, (panel_width + T.EDGE) if open else 0.0)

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
