extends Control

const T = preload("res://ui/kit/tokens.gd")
const NIGHT_THEME = preload("res://ui/kit/theme.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const ICON = preload("res://ui/kit/icon.gd")
const HUD = preload("res://ui/kit/hud.gd")
const UNREAD = preload("res://ui/kit/unread.gd")
const TIME_BAR = preload("res://ui/kit/time_bar.gd")
const STOP_NOTICE = preload("res://ui/kit/stop_notice.gd")
const WAR_SCENE = preload("res://ui/war/war_scene.gd")
const ENGLISH = preload("res://ui/strings.en.translation")
const FLAG = preload("res://ui/nation_flag.gd")
const ANDROID_LIFECYCLE = preload("res://app/android_lifecycle.gd")
const NO_MARGINS := {"left": 0, "top": 0, "right": 0, "bottom": 0}
const PAGE_TABLE = preload("res://ui/shell_pages.gd")
const SHELL_DECISION = preload("res://ui/shell_decision.gd")
const SHELL_PROVINCE = preload("res://ui/shell_province.gd")
const SHELL_MENU = preload("res://ui/shell_menu.gd")
const AUDIO_MANAGER = preload("res://audio/audio_manager.gd")
const SHELL_CUES = preload("res://ui/shell_cues.gd")
const FIRST_STEPS = preload("res://ui/first_steps.gd")
const ENDING_PAGE = preload("res://ui/ending_page.gd")
const SettingsStore = preload("res://ui/settings_store.gd")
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
var _pages: RefCounted
var _decision: RefCounted
var _province: RefCounted
var _base_font_size := T.SIZE_BODY  # the scene's unscaled 14

signal campaign_choice_requested(option_id: String)

func _ready() -> void:
	TranslationServer.add_translation(ENGLISH)
	SettingsStore.load_and_apply()
	_base_font_size = theme.default_font_size if theme != null else T.SIZE_BODY
	theme = NIGHT_THEME.build(SettingsStore.font_size(_base_font_size))
	_pages = PAGE_TABLE.new(self)
	_decision = SHELL_DECISION.new(self)
	_province = SHELL_PROVINCE.new(self)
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


## O9: the saved text size on the whole shell, from the unscaled base, then one fresh layout.
func apply_settings() -> void:
	theme = NIGHT_THEME.build(SettingsStore.font_size(_base_font_size))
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

## The names the rest of the screen code calls; the work is in the three helpers.
func _toggle_campaign_menu() -> void:
	_pages._toggle_campaign_menu()

func open_campaign_page(page: String) -> void:
	_pages.open_campaign_page(page)

func _issue_order(order: Dictionary) -> Dictionary:
	return _pages._issue_order(order)

func _clear_campaign_page() -> void:
	_pages._clear_campaign_page()

func _open_sample() -> void:
	_pages._open_sample()

func _show_campaign_decision() -> void:
	_decision._show_campaign_decision()

func _on_decision_set_aside() -> void:
	_decision._on_decision_set_aside()

func _has_pending_decision() -> bool:
	return _decision._has_pending_decision()

func _set_decision_button(is_shown: bool) -> void:
	_decision._set_decision_button(is_shown)

func _build_decision_button() -> void:
	_decision._build_decision_button()

func _light(group: String) -> void:
	_pages._light(group)

func _give_campaign_view(page: Control) -> void:
	_pages._give_campaign_view(page)

func _on_province_selected(id: int) -> void:
	_province._on_province_selected(id)

func _open_build_for(province: String) -> void:
	_province._open_build_for(province)

func _refresh_province() -> void:
	_province._refresh_province()

func _clear_province() -> void:
	_province._clear_province()
