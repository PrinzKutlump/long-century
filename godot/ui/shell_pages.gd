extends RefCounted

## PLAY2c (#2077): the page table, and everything that opens a page in the side panel. A new page is one entry
## in PAGES (and its place in GROUPS or MENU); the shell needs no change for it.
## wire says how a page receives orders: "prop" sets exec_command, "one" calls
## configure(order), "two" calls configure(preview, order) with no preview (the page
## falls back to its own view), and "none" takes no orders.
## Optional: "reads_news" marks the unread news as read; "coach" shows the guide's advice for this month.
## A page asks the shell for things with the signals named in _connect_page.

const PARTS = preload("res://ui/kit/parts.gd")
const SAMPLE = preload("res://ui/kit/sample.gd")
const T = preload("res://ui/kit/tokens.gd")
const NOTICE_SECONDS := 4.0
const NOTICE_WIDTH := 420.0

const ORDER := [
	"nat", "eco", "pol", "dip", "mil", "trade", "research", "build", "works",
	"guide", "news", "chronicle", "ledger",
]
## The pages each rail item holds, and the pages that stay in the settings menu.
const GROUPS := {
	"nation": ["nat"], "economy": ["build", "works", "eco", "trade"], "army": ["mil"],
	"world": ["dip"], "reform": ["pol", "research"],
}
const MENU := ["news", "guide", "chronicle", "ledger"]

const PAGES := {
	"nat": {"label": "GN_NATION", "script": preload("res://ui/nation_sheet.gd"), "wire": "one"},
	"eco": {"tab": "UI_TAB_MARKETS", "label": "GN_ECONOMY", "script": preload("res://ui/economy_sheet.gd"), "wire": "prop"},
	"pol": {"tab": "UI_TAB_LAWS", "label": "GN_POLITICS", "script": preload("res://ui/politics_sheet.gd"), "wire": "prop"},
	"dip": {"label": "GN_DIPLOMACY", "script": preload("res://ui/diplomacy_sheet.gd"), "wire": "prop"},
	"mil": {"label": "GN_MILITARY", "script": preload("res://ui/military_sheet.gd"), "wire": "one"},
	"trade": {"tab": "TRADE_TITLE", "label": "TRADE_TITLE", "script": preload("res://ui/trade_sheet.gd"), "wire": "none"},
	"research": {"tab": "RESEARCH_TITLE", "label": "RESEARCH_TITLE", "script": preload("res://ui/research_sheet.gd"), "wire": "two"},
	"build": {"tab": "GN_BUILD", "label": "GN_BUILD", "script": preload("res://ui/build_places.gd"), "wire": "prop"},
	"works": {"tab": "GN_WORKS", "label": "GN_WORKS", "script": preload("res://ui/works_board.gd"), "wire": "two"},
	"dispatches": {"label": "GN_DISPATCHES", "script": preload("res://ui/dispatch.gd"), "wire": "none", "reads_news": true},
	"guide": {"label": "GN_GUIDE", "script": preload("res://ui/guide.gd"), "wire": "none", "coach": true},
	"news": {"label": "GN_NEWS", "script": preload("res://ui/news_page.gd"), "wire": "none", "reads_news": true},
	"chronicle": {"label": "GN_CHRONICLE", "script": preload("res://ui/news.gd"), "wire": "none"},
	"ledger": {"label": "GN_LEDGER", "script": preload("res://ui/ledger_page.gd"), "wire": "none"},
}


var shell: Control


func _init(owner_shell: Control) -> void:
	shell = owner_shell


static func group_of(page: String) -> String:
	for group: String in GROUPS:
		if page in GROUPS[group]:
			return group
	return ""


func _toggle_campaign_menu() -> void:
	if shell.get_node("Sheet").visible:
		shell.set_sheet_open(false)
		return
	_clear_campaign_page()
	var menu := VBoxContainer.new()
	shell._campaign_page = menu
	shell.sheet_host.add_child(menu)
	shell.get_node("Sheet").reset(tr("UI_MENU"))
	for page: String in MENU:
		var caption := tr(PAGES[page]["label"])
		if page == "news" and shell._unread.total > 0:
			caption = "%s (%d)" % [caption, shell._unread.total]
		var button := PARTS.button(caption)
		button.pressed.connect(open_campaign_page.bind(page))
		menu.add_child(button)
	menu.add_child(shell._menu.menu_button("UI_SAVE", shell._menu.open_save_menu))
	menu.add_child(shell._menu.menu_button("UI_SETTINGS", shell._menu.open_settings_page))
	menu.add_child(shell._menu.menu_button("UI_MAIN_MENU", shell._menu.go_main_menu))
	if OS.is_debug_build():
		menu.add_child(shell._menu.menu_button("UI_PARTS_SAMPLE", _open_sample))
	shell.set_sheet_open(true)

func open_campaign_page(page: String) -> void:
	if not PAGES.has(page):
		return
	_clear_campaign_page()
	var entry: Dictionary = PAGES[page]
	shell.get_node("Sheet").reset(tr(entry["label"]))
	_light(group_of(page))
	if GROUPS.get(shell._group, []).size() > 1:
		var items: Array = []
		for id: String in GROUPS[shell._group]:
			items.append([id, tr(PAGES[id]["tab"]), "Tab_" + id])
		shell.get_node("Sheet").add_tabs(items, page).selected.connect(open_campaign_page)
	shell._campaign_page = entry["script"].new()
	shell.sheet_host.add_child(shell._campaign_page)
	_wire_campaign_page(shell._campaign_page, str(entry["wire"]))
	if shell._campaign_page.has_method("attach_map") and is_instance_valid(shell._map):
		shell._campaign_page.call("attach_map", shell._map)
	_give_campaign_view(shell._campaign_page)
	shell.get_node("Sheet").pin(shell._campaign_page)
	if entry.get("reads_news", false):
		shell._unread.count_in(shell._campaign_view, true)
	if entry.get("coach", false):
		shell._campaign_page.show_coach("over", int(shell._campaign_view.get("month", 0)))
	_connect_page(shell._campaign_page)
	shell.set_sheet_open(true)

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

## What a page may ask of the shell: it declares the signal, and this joins it up.
func _connect_page(page: Control) -> void:
	if page.has_signal("decision_requested"):
		page.connect("decision_requested", shell._show_campaign_decision)
	if page.has_signal("page_requested"):
		page.connect("page_requested", open_campaign_page)
	if page.has_signal("tips_reset"):
		page.connect("tips_reset", shell._guide.reload)
	if page.has_signal("works_requested"):
		page.connect("works_requested", open_campaign_page.bind("works"))

func _give_campaign_view(page: Control) -> void:
	if page.has_method("show_campaign"):
		page.call("show_campaign", shell._campaign_view)
	elif page.has_method("set_campaign_view"):
		page.call("set_campaign_view", shell._campaign_view)

## PLAY2c: runs one order and returns the host's result. A success refreshes every open
## page next frame; a refusal shows its reason on the sheet for a few seconds.
func _issue_order(order: Dictionary) -> Dictionary:
	var host := shell.get_node_or_null("/root/CampaignHost")
	if host == null:
		_show_order_notice(tr("PLAY2C_NO_CAMPAIGN"))
		return {"ok": false}
	var result: Dictionary = host.call("ApplyOrder", order)
	var view: Dictionary = result.get("view", {})
	if bool(result.get("ok", false)):
		shell.request_cue("seal")
		shell._guide.order_done(order)
		if not view.is_empty():
			shell.set_campaign_view.call_deferred(view)
	else:
		var reason := str(result.get("txt", result.get("why", "")))
		_show_order_notice(reason if reason != "" else tr("PLAY2C_ORDER_REFUSED"))
	return result

func _show_order_notice(text: String) -> void:
	if not is_instance_valid(shell._order_notice):
		var panel := PanelContainer.new()
		panel.name = "OrderNotice"
		panel.z_index = 5
		panel.mouse_filter = Control.MOUSE_FILTER_IGNORE
		panel.anchor_left = 0.5
		panel.anchor_right = 0.5
		panel.anchor_top = 1.0
		panel.anchor_bottom = 1.0
		panel.offset_left = -NOTICE_WIDTH / 2.0
		panel.offset_right = NOTICE_WIDTH / 2.0
		panel.offset_top = -8.0
		panel.offset_bottom = -8.0
		panel.grow_horizontal = Control.GROW_DIRECTION_BOTH
		panel.grow_vertical = Control.GROW_DIRECTION_BEGIN
		var style := StyleBoxFlat.new()
		style.bg_color = T.PANEL
		style.border_color = T.BAD
		style.set_border_width_all(1)
		style.set_corner_radius_all(T.RADIUS)
		style.set_content_margin_all(T.PAD)
		panel.add_theme_stylebox_override("panel", style)
		var words := PARTS.label("", "", "Words", true)
		words.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		words.add_theme_color_override("font_color", T.INK)
		words.mouse_filter = Control.MOUSE_FILTER_IGNORE
		panel.add_child(words)
		var timer := Timer.new()
		timer.name = "Timer"
		timer.one_shot = true
		timer.wait_time = NOTICE_SECONDS
		timer.timeout.connect(_hide_order_notice)
		panel.add_child(timer)
		shell.add_child(panel)
		shell._order_notice = words
	var panel := shell._order_notice.get_parent() as PanelContainer
	shell._order_notice.text = text
	panel.visible = true
	(panel.get_node("Timer") as Timer).start(NOTICE_SECONDS)

func _hide_order_notice() -> void:
	if not is_instance_valid(shell._order_notice):
		return
	var panel := shell._order_notice.get_parent() as Control
	if panel == null:
		return
	panel.visible = false
	var timer := panel.get_node_or_null("Timer") as Timer
	if timer != null:
		timer.stop()

func _clear_campaign_page() -> void:
	_hide_order_notice()
	if is_instance_valid(shell._campaign_page):
		shell.sheet_host.remove_child(shell._campaign_page)
		shell._campaign_page.queue_free()
	shell._campaign_page = null
	_light("")
	shell._clear_province()

func _light(group: String) -> void:
	shell._group = group
	shell.get_node("Rail").select(group)
	if is_instance_valid(shell._map) and shell._map.has_method("set_buildings_shown"):
		shell._map.call("set_buildings_shown", group == "economy")  # houses and rails belong to the Economy pages

func _open_sample() -> void:
	shell.set_sheet_open(false)
	if not is_instance_valid(shell._sample):
		shell._sample = SAMPLE.new()
		shell.add_child(shell._sample)
	shell._sample.show()
