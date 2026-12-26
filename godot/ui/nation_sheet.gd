extends VBoxContainer
## The nation sheet, built from the Night atlas kit. Numbers come from the published CampaignView; the
## campaign must supply the ExecCommand adapter for every budget order. The parts are updated in place,
## so a month passing never rebuilds a slider under a finger.
## GD28-live-3 (#1202): ranking from the live ledger, credit details and the repay order.

const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const HEADER = preload("res://ui/kit/panel_header.gd")
const TABS = preload("res://ui/kit/tabs.gd")
const SLIDER = preload("res://ui/kit/slider.gd")
const ENGLISH = preload("res://ui/nation_sheet.en.translation")
const FLAG = preload("res://ui/nation_flag.gd")
const ALERTS = preload("res://ui/nation_alerts.gd")
const THEME = preload("res://ui/kit/theme.gd")
const CREDIT_MONTHS := 60
const START_YEAR := 1836
const TARIFF_MAX := 60  # percent; the sim also stops at the trade policy's own cap
const WORKS_MAX := 30  # percent; the sim refuses more
const WORKS_DEFAULT := 0.15  # the sim's share for every nation until the slider is used
const TAX_KEYS := ["NATION_TAX_POOR", "NATION_TAX_MIDDLE", "NATION_TAX_RICH"]
const SPENDING := ["edu", "adm", "soc", "mil"]

signal page_requested(page: String)
signal decision_requested

var exec_command: Callable
var _alerts: Array = []
## The shell keeps these two in place above the scrolling content (side_panel.pin).
var pinned_header: Control
var pinned_tabs: Control
var _view: Dictionary = {}
var _body: VBoxContainer
var _selected := "summary"
var _status := ""
var _shape := ""  # which parts are on screen; a change rebuilds them, anything else updates in place


func _ready() -> void:
	TranslationServer.add_translation(ENGLISH)
	add_theme_constant_override("separation", T.GAP)
	var header := HEADER.new("NationName", "NationFlag")
	header.name = "Header"
	pinned_header = header
	add_child(header)
	var tabs := TABS.new()
	tabs.name = "NationTabs"
	pinned_tabs = tabs
	add_child(tabs)
	tabs.setup([
		["summary", tr("NATION_TAB_SUMMARY"), "Summary"], ["taxes", tr("NATION_TAB_TAXES"), "Taxes"],
		["spending", tr("NATION_TAB_SPEND"), "Spending"], ["aims", tr("NATION_TAB_AIMS"), "Aims"],
	], _selected)
	tabs.selected.connect(_select)
	_body = PARTS.column(T.GAP)
	_body.name = "Details"
	add_child(_body)
	_render()


func set_campaign_view(view: Dictionary) -> void:
	_view = view
	if is_node_ready():
		_render()


## command(order) runs ExecCommand and returns {ok, txt|why, view?}.
func configure(command: Callable) -> void:
	exec_command = command
	if is_node_ready() and not _view.is_empty():
		_shape = ""
		_render()


## The campaign bridge exposes apply(command); apply returns a fresh view.
func configure_bridge(bridge: Object) -> void:
	configure(Callable(bridge, "apply"))


func _select(section: String) -> void:
	_selected = section
	_status = ""
	_shape = ""
	_render()


func _render() -> void:
	var nation: Dictionary = _view.get("nation", {})
	var routed := exec_command.is_valid()
	var shape := "none"
	if not nation.is_empty():
		var aims: Variant = _view.get("aims")
		_alerts = ALERTS.find(_view, self).slice(0, 3) if _selected == "summary" else []
		shape = "%s %s %s %s %s %s" % [_selected, routed, float(nation.get("debt", 0)) > 0,
			float(nation.get("noBorrow", 0)) > float(_view.get("month", 0)),
			(aims as Array).size() if aims is Array else 0,
			_alerts.map(func(row): return row["id"] + row["go"])]
	var fresh := shape != _shape
	_shape = shape
	if fresh:
		for child in _body.get_children():
			_body.remove_child(child)
			child.queue_free()
	_body.add_theme_constant_override("separation", T.GAP - 2 if _selected == "summary" else T.GAP)
	_render_header(nation)
	if nation.is_empty():
		if fresh:
			_body.add_child(PARTS.label(tr("NATION_UNAVAILABLE"), "", "Unavailable"))
		return
	var stats: Dictionary = nation.get("stat", {})
	match _selected:
		"summary":
			_summary(nation, stats, fresh)
		"taxes":
			_taxes(nation, stats, fresh)
		"spending":
			_spending(nation, stats, fresh)
		"aims":
			_aims(fresh)
	var status := _body.find_child("OrderStatus", false, false) as Label
	if status == null and not _status.is_empty():
		status = PARTS.label("", "Small", "OrderStatus", true)
		_body.add_child(status)
	if status != null:
		status.text = _status


func _render_header(nation: Dictionary) -> void:
	var header := pinned_header as HEADER
	header.title.text = str(_view.get("name", ""))
	if nation.is_empty():
		header.flag.texture = null
		header.flag.visible = false
		header.set_sub("")
		header.set_figure("", "", T.INK)
		return
	_set_flag(nation)
	var stats: Dictionary = nation.get("stat", {})
	if _selected == "summary":  # the top box already shows the money and its monthly change
		var rank := _player_rank()
		var line := _lookup("GOV", nation.get("gov", ""))
		if rank > 0:
			line = tr("NATION_ROW") % [line, tr("NATION_RANK_SHORT") % _ordinal(rank)]
		header.set_sub(line)
		header.set_figure("", "", T.INK)
		return
	var net := float(stats.get("net", 0))
	var income := float(stats.get("inc", 0))
	header.set_sub(tr("NATION_IN_OUT") % [PARTS.money(income), PARTS.money(float(stats.get("exp", income - net)))])
	header.set_figure(PARTS.signed_money(net), tr("NATION_A_MONTH"), T.GOOD if net >= 0 else T.BAD)


## flagOf: a formed nation shows the formed tag's flag, as src/flags.js:30 does.
func _set_flag(nation: Dictionary) -> void:
	var tag := str(nation.get("tag", _view.get("country", "")))
	var raw_formed: Variant = nation.get("formed", _view.get("formed"))
	var formed := "" if raw_formed == null else str(raw_formed)
	var flag := (pinned_header as HEADER).flag
	flag.texture = FLAG.texture_for(tag, formed)
	flag.visible = true


func _summary(nation: Dictionary, stats: Dictionary, fresh: bool) -> void:
	_needs(fresh)
	# Trend lines only where the campaign keeps a history: yearly income and rank (none on the headline).
	var trend: Dictionary = _view.get("trend", {})
	_headline([
		["Treasury", "NATION_TREASURY", PARTS.money(float(_view.get("treasury", 0)))],
		["People", "NATION_PEOPLE", PARTS.people(float(stats.get("pop", 0)))],
		["Debt", "NATION_DEBT", PARTS.money(float(nation.get("debt", 0)))],
	])
	if fresh:
		_body.add_child(PARTS.label(tr("NATION_MORE"), "Muted", "More"))
	var rank := _player_rank()
	var rank_text := tr("NATION_RANK_UNAVAILABLE")
	if rank > 0:
		rank_text = tr("NATION_RANK_OF") % [_ordinal(rank), (_view.get("ledger", []) as Array).size()]
	var tiles := [
		["Rank", "NATION_RANK", rank_text], ["Prestige", "NATION_PRESTIGE", str(floori(float(nation.get("pres", 0)) + 0.5))],
		["Literacy", "NATION_LITERACY", _percent(float(stats.get("lit", 0)))],
		["AnnualIncome", "NATION_ANNUAL_INCOME", PARTS.money(float(stats.get("gdp", 0)) * 12.0)],
		["Status", "NATION_STATUS", tr("NATION_CIVILIZED") if nation.get("civ", false) else tr("NATION_UNRECOGNIZED")],
		["Government", "NATION_GOVERNMENT", _lookup("GOV", nation.get("gov", ""))],
		["Party", "NATION_PARTY", _lookup("PARTY", nation.get("ideo", ""))],
		["Economy", "NATION_ECONOMY", _lookup("ECON", nation.get("econ", ""))],
		["Trade", "NATION_TRADE_POLICY", _lookup("TRADE", nation.get("trade", ""))],
		["WarExhaustion", "NATION_WAR_EXHAUSTION", tr("NATION_PART_OF") % [floori(float(nation.get("we", 0)) + 0.5), 100]],
		["Infamy", "NATION_INFAMY", tr("NATION_DECIMAL_PART_OF") % [float(nation.get("infamy", 0)), 25]],
	]
	var lines := {"AnnualIncome": trend.get("inc", []),
		"Rank": (trend.get("rank", []) as Array).map(func(place): return -float(place))}  # up is better
	_tiles("Tiles", tiles, fresh, lines)


## Up to three things to act on, each with a gold button that opens where it is done.
func _needs(fresh: bool) -> void:
	if fresh:
		_body.add_child(PARTS.label(tr("NATION_NEEDS"), "Muted", "NeedsHeading"))
		if _alerts.is_empty():
			var calm := PARTS.card("Calm")
			calm.theme_type_variation = "Well"
			var words := PARTS.column(2)
			calm.add_child(words)
			words.add_child(PARTS.label(tr("NATION_CALM"), "", "CalmTitle", true))
			words.add_child(PARTS.label(tr("NATION_CALM_WHY"), "Muted", "CalmWhy", true))
			_body.add_child(calm)
		for index in _alerts.size():
			var card := PARTS.card("Need%d" % index)
			# Slimmer than a stock card so three of them and the tiles fit without scrolling.
			card.add_theme_stylebox_override("panel", _slim_well(3))
			var line := PARTS.row()
			card.add_child(line)
			var words := PARTS.column(0)
			words.alignment = BoxContainer.ALIGNMENT_CENTER
			line.add_child(words)
			words.add_child(PARTS.label("", "", "NeedTitle", true))
			words.add_child(PARTS.label("", "Muted", "NeedDetail", true))
			var button := PARTS.button(_alerts[index]["button"], "Primary", "Go%d" % index)
			button.custom_minimum_size.x = 84
			button.size_flags_vertical = Control.SIZE_SHRINK_CENTER
			button.pressed.connect(_go.bind(_alerts[index]["go"]))
			line.add_child(button)
			_body.add_child(card)
	for index in _alerts.size():
		var card := _body.get_node("Need%d" % index)
		(card.find_child("NeedTitle", true, false) as Label).text = _alerts[index]["title"]
		(card.find_child("NeedDetail", true, false) as Label).text = _alerts[index]["detail"]


func _slim_well(margin: int) -> StyleBoxFlat:
	var style := THEME.well()
	style.content_margin_top = margin
	style.content_margin_bottom = margin
	return style


func _go(target: String) -> void:
	if target == "decision":
		decision_requested.emit()
	elif target == "spending":
		(pinned_tabs as TABS).select(target)
	else:
		page_requested.emit(target)


## Three small number tiles side by side.
func _headline(rows: Array) -> void:
	var line := _body.get_node_or_null("Headline") as HBoxContainer
	if line == null:
		line = PARTS.row()
		line.name = "Headline"
		_body.add_child(line)
		for row: Array in rows:
			var tile := PARTS.stat_tile(row[0], tr(row[1]), "")
			tile.add_theme_stylebox_override("panel", _slim_well(5))
			line.add_child(tile)
	for row: Array in rows:
		PARTS.set_tile(line.get_node(row[0] as String), row[2])


func _taxes(nation: Dictionary, stats: Dictionary, fresh: bool) -> void:
	_tiles("Revenue", [
		["TaxRevenue", "NATION_TAXES", PARTS.money(float(stats.get("taxes", 0)))],
		["TariffRevenue", "NATION_TARIFFS", PARTS.money(float(stats.get("tariffs", 0)))],
	], fresh)
	var taxes: Array = nation.get("tax", [])
	var efficiency: Dictionary = nation.get("eff", {})
	var collected := tr("NATION_TAX_COLLECTED") % _percent(float(efficiency.get("tax", 0)))
	for index in mini(taxes.size(), 3):
		_rate("tax%d" % index, "TaxRate%d" % index, tr(TAX_KEYS[index]), roundi(float(taxes[index]) * 100.0),
			collected if index == 0 else "")
	# Interim slider (owner, 22 Dec): tariffs change by bill once #2017 lands.
	_rate("tariff", "TariffRate", tr("NATION_TARIFF_RATE"), roundi(float(nation.get("tariff", 0)) * 100.0), "", TARIFF_MAX)
	if fresh:
		_body.add_child(PARTS.label(tr("NATION_TARIFF_INTERIM"), "Muted", "TariffInterim", true))
	_rate("works", "PublicWorks", tr("NATION_PUBLIC_WORKS"),
		roundi(float(nation.get("works", WORKS_DEFAULT)) * 100.0), "", WORKS_MAX)
	_tiles("Owed", [
		["Debt", "NATION_DEBT", PARTS.money(float(nation.get("debt", 0))),
			tr("NATION_CREDIT_LIMIT") % PARTS.money(_credit_limit(stats))],
		["Interest", "NATION_INTEREST", PARTS.money(float(stats.get("interest", 0)))],
	], fresh)
	_no_orders(fresh)


func _spending(nation: Dictionary, stats: Dictionary, fresh: bool) -> void:
	var spending: Dictionary = nation.get("sp", {})
	var efficiency: Dictionary = nation.get("eff", {})
	var effects := {
		"edu": tr("NATION_EFFECT_EDU") % _percent(float(stats.get("lit", 0))),
		"adm": tr("NATION_EFFECT_ADM") % _percent(float(efficiency.get("admin", 0))),
	}
	for key: String in SPENDING:
		_rate(key, "Spending_" + key, tr("NATION_SPEND_" + key.to_upper()),
			roundi(float(spending.get(key, 0)) * 100.0), effects.get(key, ""))
	_money_tiles(stats, fresh)
	_debt(nation, stats, fresh)
	_no_orders(fresh)


func _money_tiles(stats: Dictionary, fresh: bool) -> void:
	var net := float(stats.get("net", 0))
	var treasury := float(_view.get("treasury", 0))
	var reserve := ""
	if net < 0:
		reserve = tr("NATION_NO_RESERVES")
		if treasury > 0:
			var months := floori(treasury / -net)
			reserve = tr("NATION_ONE_MONTH_RESERVES") if months == 1 else tr("NATION_MONTHS_RESERVES") % months
	_tiles("Money", [
		["Treasury", "NATION_TREASURY", PARTS.money(treasury), reserve],
		["Pay", "NATION_PAY", PARTS.money(float(stats.get("pay", 0)))],
		["Supplies", "NATION_SUPPLIES", PARTS.money(float(stats.get("gov", 0)))],
		["Interest", "NATION_INTEREST", PARTS.money(float(stats.get("interest", 0)))],
	], fresh)


func _debt(nation: Dictionary, stats: Dictionary, fresh: bool) -> void:
	var credit := _credit_limit(stats)
	var debt := float(nation.get("debt", 0))
	var no_borrow := float(nation.get("noBorrow", 0))
	var lock := ""
	if no_borrow > float(_view.get("month", 0)):
		lock = tr("NATION_CREDIT_LOCK") % (START_YEAR + ceili(no_borrow / 12.0))
	_tiles("Borrowing", [
		["Credit", "NATION_DEBT", PARTS.money(debt), tr("NATION_CREDIT_LIMIT") % PARTS.money(credit)],
		["InterestRate", "NATION_INTEREST_RATE", tr("NATION_PER_YEAR") % _percent(_interest_rate(nation, stats))],
	], fresh)
	if fresh:
		_body.add_child(PARTS.bar(debt / credit, T.BAD, "DebtBar"))
		if not lock.is_empty():
			_body.add_child(PARTS.label(lock, "Bad", "CreditLock", true))
		if debt > 0:
			var routed := exec_command.is_valid()
			_action("RepayLoans", "NATION_REPAY_ALL", {"kind": "repayall"}, "" if routed else "NATION_ORDERS_UNAVAILABLE")
			_action("DefaultDebt", "NATION_DEFAULT", {}, "NATION_DEFAULT_UNAVAILABLE")
	(_body.get_node("DebtBar") as Control).set("share", debt / credit)


func _credit_limit(stats: Dictionary) -> float:
	return maxf(500.0, float(stats.get("inc", 0)) * CREDIT_MONTHS)


func _no_orders(fresh: bool) -> void:
	if fresh and not exec_command.is_valid():
		_body.add_child(PARTS.label(tr("NATION_BUDGET_EDITS_UNAVAILABLE"), "Muted", "BudgetEditsUnavailable", true))


## rows: [[node_name, title_key, figure, note?], ...], two tiles across.
func _tiles(group: String, rows: Array, fresh: bool, lines: Dictionary = {}) -> void:
	var grid := _body.get_node_or_null(group) as GridContainer
	if grid == null:
		grid = GridContainer.new()
		grid.name = group
		grid.columns = 2
		grid.add_theme_constant_override("h_separation", T.GAP)
		grid.add_theme_constant_override("v_separation", T.GAP)
		_body.add_child(grid)
		for row: Array in rows:
			grid.add_child(PARTS.stat_tile(row[0], tr(row[1]), ""))
	for row: Array in rows:
		PARTS.set_tile(grid.get_node(row[0] as String), row[2], row[3] if row.size() > 3 else "",
			lines.get(row[0], []))


func _rate(item: String, node_name: String, title: String, percent: int, effect: String, maximum: int = 100) -> void:
	var control := _body.get_node_or_null(node_name + "Controls") as SLIDER
	if control == null:
		control = SLIDER.new(node_name, maximum)
		control.changed.connect(_send_budget.bind(item))
		_body.add_child(control)
	control.set_data(title, percent, effect, "", exec_command.is_valid())


func _send_budget(value: int, item: String) -> void:
	if item == "tariff":
		# A tariff can start above its trade policy's limit. Any step down lands on the limit at least,
		# or the rules would refuse it and the button would seem dead.
		var limit := int(_view.get("tariffMax", TARIFF_MAX))
		if value < roundi(float(_view.get("nation", {}).get("tariff", 0)) * 100.0):
			value = mini(value, limit)
	_order({"kind": "budget", "item": item, "value": value})


func _action(node_name: String, key: String, command: Dictionary, reason_key: String) -> void:
	var button := PARTS.button(tr(key), "Primary" if reason_key.is_empty() else "", node_name,
		"" if reason_key.is_empty() else tr(reason_key))
	button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	if reason_key.is_empty():
		button.pressed.connect(_order.bind(command))
	_body.add_child(button)
	if not reason_key.is_empty():
		_body.add_child(PARTS.label(tr(reason_key), "Muted", node_name + "Reason", true))


func _order(command: Dictionary) -> void:
	if not exec_command.is_valid():
		_status = tr("NATION_ORDERS_UNAVAILABLE")
		_render()
		return
	var result: Variant = exec_command.call(command)
	_status = tr("NATION_ORDER_SENT")
	if result is Dictionary:
		_status = str(result.get("txt", result.get("why", tr("NATION_ORDER_SENT"))))
	if result is Dictionary and result.get("view") is Dictionary:
		set_campaign_view(result["view"])
	else:
		_render()


## The rank of the player in the live ledger, or 0 when the bridge publishes no rankings.
func _player_rank() -> int:
	var tag := str(_view.get("country", ""))
	var ledger: Array = _view.get("ledger", [])
	for index in ledger.size():
		var row: Variant = ledger[index]
		if row is Dictionary and str(row.get("tag", "")) == tag:
			return int(row.get("rank", index + 1))
	return 0


## interestRate(c) from src/econ.js:216, ranked by position in G.rank.
func _interest_rate(nation: Dictionary, stats: Dictionary) -> float:
	var index := _player_rank() - 1
	var income := maxf(1.0, float(stats.get("inc", 0)))
	var debt := float(nation.get("debt", 0))
	var share := debt / (income * 12.0)
	var base := 0.06
	if index >= 0 and index < 8:
		base = 0.03
	elif index >= 0 and index < 20:
		base = 0.045
	return base + 0.012 * share + 0.004 * share * share


func _ordinal(value: int) -> String:
	var rest := value % 100
	if rest >= 11 and rest <= 13:
		return "%d%s" % [value, tr("NATION_ORD_TH")]
	match value % 10:
		1:
			return "%d%s" % [value, tr("NATION_ORD_ST")]
		2:
			return "%d%s" % [value, tr("NATION_ORD_ND")]
		3:
			return "%d%s" % [value, tr("NATION_ORD_RD")]
	return "%d%s" % [value, tr("NATION_ORD_TH")]


## Aims are rows published by the campaign bridge: t (title), now, goal and p (0 to 1).
func _aims(fresh: bool) -> void:
	var published: Variant = _view.get("aims")
	var rows: Array = published if published is Array else []
	if rows.is_empty():
		if fresh:
			_body.add_child(PARTS.label(tr("NATION_AIMS_UNAVAILABLE"), "", "AimsUnavailable", true))
			_body.add_child(PARTS.label(tr("NATION_AIMS_BRIDGE"), "Muted", "AimsBridge", true))
		return
	for index in rows.size():
		var aim: Variant = rows[index]
		if not aim is Dictionary:
			continue
		var progress := clampf(float(aim.get("p", 0)), 0.0, 1.0)
		var card := _body.get_node_or_null("AimCard%d" % index)
		if card == null:
			card = PARTS.card("AimCard%d" % index)
			card.theme_type_variation = "Well"
			var box := PARTS.column(4)
			card.add_child(box)
			box.add_child(PARTS.label("", "", "Aim%d" % index, true))
			box.add_child(PARTS.bar(0.0, T.ACC, "Bar"))
			box.add_child(PARTS.label("", "Muted", "AimProgress%d" % index))
			_body.add_child(card)
		(card.find_child("Aim%d" % index, true, false) as Label).text = tr("NATION_AIM_ROW") % [
			aim.get("t", ""), aim.get("now", ""), aim.get("goal", "")]
		card.find_child("Bar", true, false).set("share", progress)
		(card.find_child("AimProgress%d" % index, true, false) as Label).text = tr("NATION_AIM_PROGRESS") % floori(
			progress * 100.0 + 0.5)


func _lookup(category: String, id: String) -> String:
	var key := "NATION_%s_%s" % [category, id.to_upper()]
	var translated := tr(key)
	return tr("NATION_UNAVAILABLE") if translated == key else translated


func _percent(value: float) -> String:
	return "%d%%" % floori(value * 100.0 + 0.5)
