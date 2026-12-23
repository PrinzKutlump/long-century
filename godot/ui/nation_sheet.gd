extends "res://ui/page_kit.gd"
## "Budget & nation", the old game's nat page (src/ui3.js pgNat): headpiece, jump pills and the
## State, Budget, Taxes and Spending frames. Every order goes through exec_command.

const PARCH_SLIDER = preload("res://ui/parch_slider.gd")
const ENGLISH = preload("res://ui/nation_sheet.en.translation")
const FLAG = preload("res://ui/nation_flag.gd")
const VIGNETTE = preload("res://art/ui/vignette_nat.svg")
const CREDIT_MONTHS := 60
const START_YEAR := 1836
const COALITION_AT := 25
## Highest tariff each trade policy allows, in percent (src/defs.js TRADE).
const TARIFF_MAX := {"free": 15, "prot": 60}
var exec_command: Callable
var _view: Dictionary = {}
var _status := ""
var _status_item := ""  # the slider the status line belongs under
var _dragging := false


func _ready() -> void:
	TranslationServer.add_translation(ENGLISH)
	_render()


func set_campaign_view(view: Dictionary) -> void:
	_view = view
	# A month may pass while a thumb is held; redraw after the finger lifts.
	if is_node_ready() and not _dragging:
		_render()


## command(order) runs ExecCommand and returns {ok, txt|why, view?}.
func configure(command: Callable) -> void:
	exec_command = command
	if is_node_ready() and not _view.is_empty():
		_render()


## The campaign bridge exposes apply(command); apply returns a fresh view.
func configure_bridge(bridge: Object) -> void:
	configure(Callable(bridge, "apply"))


func _render() -> void:
	clear_page()
	var nation: Dictionary = _view.get("nation", {})
	if nation.is_empty():
		var missing := UI.label(tr("NATION_UNAVAILABLE"), 16, UI.MUTED, UI.ITALIC)
		missing.name = "Unavailable"
		add_child(missing)
		return
	var rule := "%s, %s rule" % [_lookup("GOV", nation.get("gov", "")), _lookup("PARTY", nation.get("ideo", ""))]
	headpiece(VIGNETTE, str(_view.get("name", "")), rule, "NationName")
	_add_flag(nation)
	var names := [tr("NATION_SECTION_STATE"), tr("NATION_SECTION_BUDGET"), tr("NATION_SECTION_TAXES"),
		tr("NATION_SECTION_SPENDING")]
	if _view.get("aims") is Array:
		names.append(tr("NATION_TAB_AIMS"))
	jumpbar(names)
	var stats: Dictionary = nation.get("stat", {})
	_state(frame(tr("NATION_STATE_TITLE")), nation, stats)
	_budget(frame(tr("NATION_BUDGET_TITLE"), _signed(float(stats.get("net", 0))), tr("NATION_BUDGET_NOTE")), nation, stats)
	_taxes(frame(tr("NATION_SECTION_TAXES"), "", tr("NATION_TAXES_NOTE")), nation)
	_spending(frame(tr("NATION_SECTION_SPENDING"), "", tr("NATION_SPENDING_NOTE")), nation)
	if _view.get("aims") is Array:
		_aims(frame(tr("NATION_TAB_AIMS")))
	pass_touches(self)


## flagOf: a formed nation shows the formed tag's flag, as src/flags.js:30 does.
func _add_flag(nation: Dictionary) -> void:
	var tag := str(nation.get("tag", _view.get("country", "")))
	var raw_formed: Variant = nation.get("formed", _view.get("formed"))
	var flag := TextureRect.new()
	flag.name = "NationFlag"
	flag.texture = FLAG.texture_for(tag, "" if raw_formed == null else str(raw_formed))
	flag.custom_minimum_size = Vector2(45, 30)
	flag.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	flag.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	flag.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	flag.mouse_filter = Control.MOUSE_FILTER_IGNORE
	get_child(0).add_child(flag)
	get_child(0).move_child(flag, 1)


func _state(body: VBoxContainer, nation: Dictionary, stats: Dictionary) -> void:
	var tiles := grid(body)
	var rank := _player_rank()
	if rank > 0:
		var total: int = (_view.get("ledger", []) as Array).size()
		tile(tiles, "Rank", tr("NATION_RANK"), tr("NATION_RANK_OF") % [ordinal(rank, self), total],
			tr("NATION_GREAT_POWER") if rank <= 8 else tr("NATION_AMONG"))
	else:
		tile(tiles, "RankUnavailable", tr("NATION_RANK"), "—", tr("NATION_RANK_UNAVAILABLE"))
	tile(tiles, "People", tr("NATION_PEOPLE"), people(float(stats.get("pop", 0))),
		tr("NATION_LITERACY") + " " + percent(float(stats.get("lit", 0))))
	tile(tiles, "AnnualIncome", tr("NATION_ANNUAL_INCOME"), money(float(stats.get("gdp", 0)) * 12.0), tr("NATION_A_YEAR"))
	tile(tiles, "Literacy", tr("NATION_LITERACY"), percent(float(stats.get("lit", 0))), tr("NATION_OF_PEOPLE"))
	fact(body, "Government", tr("NATION_GOVERNMENT"), _lookup("GOV", nation.get("gov", "")))
	fact(body, "Party", tr("NATION_PARTY"), _lookup("PARTY", nation.get("ideo", "")))
	fact(body, "Economy", tr("NATION_ECONOMY"), _lookup("ECON", nation.get("econ", "")))
	fact(body, "Trade", tr("NATION_TRADE_POLICY"), _lookup("TRADE", nation.get("trade", "")))
	var civil := bool(nation.get("civ", false))
	fact(body, "Status", tr("NATION_STATUS"), tr("NATION_CIVILIZED") if civil else tr("NATION_UNRECOGNIZED"),
		UI.TURQ if civil else UI.RED)
	var prestige := float(nation.get("pres", 0))
	gauge(body, "Prestige", tr("NATION_PRESTIGE"), prestige / maxf(150.0, prestige), str(floori(prestige + 0.5)), UI.GOLD)
	var tired := float(nation.get("we", 0))
	gauge(body, "WarExhaustion", tr("NATION_WAR_EXHAUSTION"), tired / 100.0,
		tr("NATION_PART_OF") % [floori(tired + 0.5), 100], UI.RED if tired >= 40 else UI.GOLD, 0.5)
	var infamy := float(nation.get("infamy", 0))
	gauge(body, "Infamy", tr("NATION_INFAMY"), infamy / (COALITION_AT * 1.2),
		tr("NATION_DECIMAL_PART_OF") % [infamy, COALITION_AT], UI.RED if infamy > COALITION_AT - 6 else UI.GOLD, 1.0 / 1.2)


func _budget(body: VBoxContainer, nation: Dictionary, stats: Dictionary) -> void:
	var net := float(stats.get("net", 0))
	var treasury := float(_view.get("treasury", 0))
	var debt := float(nation.get("debt", 0))
	var reserve := tr("NATION_IN_BLACK")
	if net < 0:
		var months := floori(treasury / -net) if treasury > 0 else 0
		if months <= 0:
			reserve = tr("NATION_NO_RESERVES")
		else:
			reserve = tr("NATION_ONE_MONTH_RESERVES") if months == 1 else tr("NATION_MONTHS_RESERVES") % months
	var tiles := grid(body)
	tile(tiles, "Balance", tr("NATION_BALANCE"), _signed(net), reserve, net < 0)
	tile(tiles, "Treasury", tr("NATION_TREASURY"), money(treasury), tr("NATION_DEBT_OF") % money(debt) if debt > 0 else tr("NATION_NO_DEBT"),
		treasury < 0)
	var coming := [["Taxes", "NATION_TAXES", "taxes"], ["Tariffs", "NATION_TARIFFS", "tariffs"]]
	var going := [["Pay", "NATION_PAY", "pay"], ["Supplies", "NATION_SUPPLIES", "gov"], ["Interest", "NATION_INTEREST", "interest"]]
	var top := 1.0
	top = maxf(top, float(stats.get("taxes", 0)) + float(stats.get("tariffs", 0)))
	top = maxf(top, float(stats.get("pay", 0)) + float(stats.get("gov", 0)) + float(stats.get("interest", 0)))
	for part: Array in [["NATION_REVENUE", coming, UI.TURQ], ["NATION_SPENDING", going, UI.RED]]:
		body.add_child(UI.smallcaps(tr(part[0]), 17))
		for row: Array in part[1]:
			var amount := float(stats.get(row[2], 0))
			gauge(body, row[0], tr(row[1]), amount / top, money(amount), part[2])
	body.add_child(UI.smallcaps(tr("NATION_CREDIT"), 17))
	var credit := maxf(500.0, float(stats.get("inc", 0)) * CREDIT_MONTHS)
	gauge(body, "Credit", tr("NATION_DEBT"), debt / credit,
		tr("NATION_MONEY_PART_OF") % [money(debt), money(credit)], UI.RED if debt > 0.8 * credit else UI.GOLD)
	fact(body, "InterestRate", tr("NATION_INTEREST_RATE"), tr("NATION_PER_YEAR") % percent(_interest_rate(nation, stats)))
	var no_borrow := float(nation.get("noBorrow", 0))
	if no_borrow > float(_view.get("month", 0)):
		var until := START_YEAR + ceili(no_borrow / 12.0)
		_note(body, "CreditLock", tr("NATION_CREDIT_LOCK") % until, UI.RED)
	if debt > 0:
		_action_button(body, "RepayLoans", "NATION_REPAY_ALL", {"kind": "repayall"}, exec_command.is_valid(),
			"NATION_ORDERS_UNAVAILABLE")
		_action_button(body, "DefaultDebt", "NATION_DEFAULT", {}, false, "NATION_DEFAULT_UNAVAILABLE")


func _taxes(body: VBoxContainer, nation: Dictionary) -> void:
	var taxes: Array = nation.get("tax", [])
	var keys := ["NATION_TAX_POOR", "NATION_TAX_MIDDLE", "NATION_TAX_RICH"]
	for index in mini(taxes.size(), 3):
		_rate(body, "tax%d" % index, "TaxRate%d" % index, keys[index], roundi(float(taxes[index]) * 100.0))
	var maximum: int = TARIFF_MAX.get(str(nation.get("trade", "")), 60)
	_rate(body, "tariff", "TariffRate", "NATION_TARIFF_RATE", roundi(float(nation.get("tariff", 0)) * 100.0), maximum)
	var share := float(nation.get("eff", {}).get("tax", 0))
	gauge(body, "TaxEfficiency", tr("NATION_TAX_EFFICIENCY"), share, percent(share), UI.TURQ)
	if not exec_command.is_valid():
		_note(body, "BudgetEditsUnavailable", tr("NATION_BUDGET_EDITS_UNAVAILABLE"), UI.RED)


func _spending(body: VBoxContainer, nation: Dictionary) -> void:
	var spending: Dictionary = nation.get("sp", {})
	for key in ["edu", "adm", "soc", "mil"]:
		var share := roundi(float(spending.get(key, 0)) * 100.0)
		_rate(body, key, "Spending_" + key, "NATION_SPEND_" + key.to_upper(), share)
	var admin := float(nation.get("eff", {}).get("admin", 0))
	gauge(body, "AdminEfficiency", tr("NATION_ADMIN_EFFICIENCY"), admin, percent(admin), UI.TURQ)


func _rate(body: VBoxContainer, item: String, node_name: String, key: String, value: int, maximum := 100) -> void:
	var row := PARCH_SLIDER.new()
	row.setup(node_name, tr(key), value, maximum, exec_command.is_valid(), info_button(tr(key), tr(key + "_NOTE")))
	row.grabbed.connect(func() -> void: _dragging = true)
	row.cancelled.connect(func() -> void:
		_dragging = false
		_render.call_deferred())
	row.committed.connect(func(chosen: int) -> void:
		_dragging = false
		_status_item = item
		_order({"kind": "budget", "item": item, "value": chosen}))
	body.add_child(row)
	if _status_item == item and not _status.is_empty():
		_note(body, "OrderStatus", _status, UI.TURQ)


func _note(body: Control, node_name: String, text: String, colour: Color) -> void:
	var line := UI.label(text, 14, colour, UI.ITALIC)
	line.name = node_name
	body.add_child(line)


func _action_button(body: Control, node_name: String, key: String, command: Dictionary, enabled: bool, reason_key: String) -> void:
	var button := UI.pill(tr(key), enabled)
	button.name = node_name
	if enabled:
		button.pressed.connect(func() -> void:
			_status_item = "debt"
			_order(command))
	else:
		UI.disable(button)
		button.tooltip_text = tr(reason_key)
	body.add_child(button)
	if not enabled:
		_note(body, node_name + "Reason", tr(reason_key), UI.MUTED)


func _order(command: Dictionary) -> void:
	if not exec_command.is_valid():
		_status = tr("NATION_ORDERS_UNAVAILABLE")
		_render()
		return
	var result: Variant = exec_command.call(command)
	_status = tr("NATION_ORDER_SENT")
	if result is Dictionary:
		_status = str(result.get("txt", result.get("why", tr("NATION_ORDER_SENT"))))
		if command.get("kind") == "budget" and bool(result.get("ok", false)):
			_status += " " + tr("NATION_SHOWS_LATER")
	if result is Dictionary and result.get("view") is Dictionary:
		set_campaign_view(result["view"])
	else:
		_render()


func _signed(value: float) -> String:
	return ("+" if value >= 0 else "−") + money(absf(value))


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


static func ordinal(value: int, on: Object) -> String:
	var rest := value % 100
	var key := "NATION_ORD_TH"
	if rest < 11 or rest > 13:
		key = {1: "NATION_ORD_ST", 2: "NATION_ORD_ND", 3: "NATION_ORD_RD"}.get(value % 10, key)
	return "%d%s" % [value, on.tr(key)]


func _aims(body: VBoxContainer) -> void:
	var rows: Array = _view.get("aims")
	for index in rows.size():
		var aim: Variant = rows[index]
		if not aim is Dictionary:
			continue
		var progress := clampf(float(aim.get("p", 0)), 0.0, 1.0)
		gauge(body, "Aim%d" % index, str(aim.get("t", "")), progress, percent(progress), UI.GOLD)
		_note(body, "AimGoal%d" % index, "%s → %s" % [aim.get("now", ""), aim.get("goal", "")], UI.MUTED)


func _lookup(category: String, id: String) -> String:
	var key := "NATION_%s_%s" % [category, id.to_upper()]
	var translated := tr(key)
	return tr("NATION_UNAVAILABLE") if translated == key else translated
