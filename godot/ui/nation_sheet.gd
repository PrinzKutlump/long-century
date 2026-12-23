extends VBoxContainer
## The nation sheet. Numbers come from the published CampaignView; the campaign must
## supply the ExecCommand adapter for every budget order.
## GD28-live-3 (#1202): ranking from the live ledger, credit details and the repay order.

const SCROLL_SLIDER = preload("res://ui/scroll_slider.gd")
const ENGLISH = preload("res://ui/nation_sheet.en.translation")
const FLAG = preload("res://ui/nation_flag.gd")
const MIN_TOUCH := Vector2(44, 44)
const CREDIT_MONTHS := 60
const START_YEAR := 1836
const TARIFF_MAX := 60  # percent; the sim also stops at the trade policy's own cap

var exec_command: Callable
var _view: Dictionary = {}
var _tabs := ButtonGroup.new()
var _flag: TextureRect
var _title: Label
var _body: VBoxContainer
var _selected := "summary"
var _status := ""
var _dragging := ""  # the budget item whose slider the player is holding
var _drag_value := 0.0


func _ready() -> void:
	TranslationServer.add_translation(ENGLISH)
	var header := HBoxContainer.new()
	header.name = "Header"
	header.add_theme_constant_override("separation", 8)
	add_child(header)
	_flag = TextureRect.new()
	_flag.name = "NationFlag"
	_flag.custom_minimum_size = Vector2(45, 30)
	_flag.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	_flag.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	_flag.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	_flag.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	header.add_child(_flag)
	_title = _add_text(header, "NationName", "")
	_title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_title.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	var tabs := HBoxContainer.new()
	add_child(tabs)
	_add_tab(tabs, "summary", "NATION_TAB_SUMMARY", "Summary")
	_add_tab(tabs, "budget", "NATION_TAB_BUDGET", "Budget")
	_add_tab(tabs, "aims", "NATION_TAB_AIMS", "Aims")
	_body = VBoxContainer.new()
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
		_render()


## The campaign bridge exposes apply(command); apply returns a fresh view.
func configure_bridge(bridge: Object) -> void:
	configure(Callable(bridge, "apply"))


func _add_tab(parent: Control, section: String, key: String, node_name: String) -> void:
	var button := Button.new()
	button.name = node_name
	button.text = tr(key)
	button.custom_minimum_size = MIN_TOUCH
	button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	button.toggle_mode = true
	button.button_group = _tabs
	button.button_pressed = section == _selected
	button.pressed.connect(_select.bind(section))
	parent.add_child(button)


func _select(section: String) -> void:
	_selected = section
	_status = ""
	_render()


func _render() -> void:
	for child in _body.get_children():
		_body.remove_child(child)
		child.queue_free()
	_title.text = str(_view.get("name", ""))
	var nation: Dictionary = _view.get("nation", {})
	if nation.is_empty():
		_flag.texture = null
		_add_text(_body, "Unavailable", tr("NATION_UNAVAILABLE"))
		return
	_set_flag(nation)
	var stats: Dictionary = nation.get("stat", {})
	match _selected:
		"summary":
			_summary(nation, stats)
		"budget":
			_budget(nation, stats)
		"aims":
			_aims()
	if not _status.is_empty():
		_add_text(_body, "OrderStatus", _status)


## flagOf: a formed nation shows the formed tag's flag, as src/flags.js:30 does.
func _set_flag(nation: Dictionary) -> void:
	var tag := str(nation.get("tag", _view.get("country", "")))
	var raw_formed: Variant = nation.get("formed", _view.get("formed"))
	var formed := "" if raw_formed == null else str(raw_formed)
	_flag.texture = FLAG.texture_for(tag, formed)


func _summary(nation: Dictionary, stats: Dictionary) -> void:
	_rank_row()
	_row("People", "NATION_PEOPLE", _people(float(stats.get("pop", 0))))
	_row("Literacy", "NATION_LITERACY", _percent(float(stats.get("lit", 0))))
	_row("AnnualIncome", "NATION_ANNUAL_INCOME", _money(float(stats.get("gdp", 0)) * 12.0))
	_row("Government", "NATION_GOVERNMENT", _lookup("GOV", nation.get("gov", "")))
	_row("Party", "NATION_PARTY", _lookup("PARTY", nation.get("ideo", "")))
	_row("Economy", "NATION_ECONOMY", _lookup("ECON", nation.get("econ", "")))
	_row("Trade", "NATION_TRADE_POLICY", _lookup("TRADE", nation.get("trade", "")))
	_row("Status", "NATION_STATUS", tr("NATION_CIVILIZED") if nation.get("civ", false) else tr("NATION_UNRECOGNIZED"))
	_row("Prestige", "NATION_PRESTIGE", str(floori(float(nation.get("pres", 0)) + 0.5)))
	_row("WarExhaustion", "NATION_WAR_EXHAUSTION", tr("NATION_PART_OF") % [floori(float(nation.get("we", 0)) + 0.5), 100])
	_row("Infamy", "NATION_INFAMY", tr("NATION_DECIMAL_PART_OF") % [float(nation.get("infamy", 0)), 25])


func _budget(nation: Dictionary, stats: Dictionary) -> void:
	var net := float(stats.get("net", 0))
	var treasury := float(_view.get("treasury", 0))
	_row("Balance", "NATION_BALANCE", ("+" if net >= 0 else "−") + _money(absf(net)))
	_row("Treasury", "NATION_TREASURY", _money(treasury))
	if net < 0:
		var reserve := tr("NATION_NO_RESERVES")
		if treasury > 0:
			var months := floori(treasury / -net)
			reserve = tr("NATION_ONE_MONTH_RESERVES") if months == 1 else tr("NATION_MONTHS_RESERVES") % months
		_add_text(_body, "Reserves", reserve)
	_add_text(_body, "Revenue", tr("NATION_REVENUE"))
	_row("Taxes", "NATION_TAXES", _money(float(stats.get("taxes", 0))))
	_row("Tariffs", "NATION_TARIFFS", _money(float(stats.get("tariffs", 0))))
	_add_text(_body, "Spending", tr("NATION_SPENDING"))
	_row("Pay", "NATION_PAY", _money(float(stats.get("pay", 0))))
	_row("Supplies", "NATION_SUPPLIES", _money(float(stats.get("gov", 0))))
	_row("Interest", "NATION_INTEREST", _money(float(stats.get("interest", 0))))
	var credit := maxf(500.0, float(stats.get("inc", 0)) * CREDIT_MONTHS)
	_row("Credit", "NATION_DEBT", tr("NATION_MONEY_PART_OF") % [_money(float(nation.get("debt", 0))), _money(credit)])
	_row("InterestRate", "NATION_INTEREST_RATE", tr("NATION_PER_YEAR") % _percent(_interest_rate(nation, stats)))
	var no_borrow := float(nation.get("noBorrow", 0))
	if no_borrow > float(_view.get("month", 0)):
		var until := START_YEAR + ceili(no_borrow / 12.0)
		_add_text(_body, "CreditLock", tr("NATION_CREDIT_LOCK") % until)
	_budget_settings(nation)
	_budget_actions(nation)


func _budget_settings(nation: Dictionary) -> void:
	_add_text(_body, "Rates", tr("NATION_RATES"))
	var taxes: Array = nation.get("tax", [])
	var tax_keys := ["NATION_TAX_POOR", "NATION_TAX_MIDDLE", "NATION_TAX_RICH"]
	for index in mini(taxes.size(), 3):
		var percent := roundi(float(taxes[index]) * 100.0)
		_rate_row("tax%d" % index, "TaxRate%d" % index, tax_keys[index], percent)
	# Interim slider (owner, 22 Dec): tariffs change by bill once #2017 lands.
	_rate_row("tariff", "TariffRate", "NATION_TARIFF_RATE", roundi(float(nation.get("tariff", 0)) * 100.0), TARIFF_MAX)
	_add_text(_body, "TariffInterim", tr("NATION_TARIFF_INTERIM"))
	var efficiency: Dictionary = nation.get("eff", {})
	_row("TaxEfficiency", "NATION_TAX_EFFICIENCY", _percent(float(efficiency.get("tax", 0))))
	var spending: Dictionary = nation.get("sp", {})
	for key in ["edu", "adm", "soc", "mil"]:
		var percent := roundi(float(spending.get(key, 0)) * 100.0)
		_rate_row(key, "Spending_" + key, "NATION_SPEND_" + key.to_upper(), percent)
	_row("AdminEfficiency", "NATION_ADMIN_EFFICIENCY", _percent(float(efficiency.get("admin", 0))))
	if not exec_command.is_valid():
		_add_text(_body, "BudgetEditsUnavailable", tr("NATION_BUDGET_EDITS_UNAVAILABLE"))


## A rate line: the readable row, then minus, slider and plus. Orders go out on release or a button press.
func _rate_row(item: String, node_name: String, key: String, percent: int, maximum: int = 100) -> void:
	var routed := exec_command.is_valid()
	var shown := percent
	if _dragging == item:
		shown = roundi(_drag_value)
	_row(node_name, key, "%d%%" % shown)
	var line := HBoxContainer.new()
	line.name = node_name + "Controls"
	line.add_theme_constant_override("separation", 8)
	_body.add_child(line)
	var minus := _step_button(node_name + "Minus", "−", item, shown, -1, routed, maximum)
	line.add_child(minus)
	var slider: HSlider = SCROLL_SLIDER.new()
	slider.name = node_name + "Slider"
	slider.min_value = 0
	slider.max_value = maximum
	slider.step = 1
	slider.value = shown
	slider.editable = routed
	slider.custom_minimum_size = Vector2(120, MIN_TOUCH.y)
	slider.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	slider.drag_started.connect(_on_slider_grabbed.bind(item, slider))
	slider.value_changed.connect(_on_slider_moved.bind(item))
	slider.drag_ended.connect(_on_slider_released.bind(item, slider))
	line.add_child(slider)
	var plus := _step_button(node_name + "Plus", "+", item, shown, 1, routed, maximum)
	line.add_child(plus)


func _step_button(node_name: String, text: String, item: String, percent: int, step: int, routed: bool, maximum: int) -> Button:
	var button := Button.new()
	button.name = node_name
	button.text = text
	button.custom_minimum_size = MIN_TOUCH
	var target := percent + step
	button.disabled = not routed or target < 0 or target > maximum
	button.pressed.connect(_send_budget.bind(item, target))
	return button


func _on_slider_grabbed(item: String, slider: HSlider) -> void:
	_dragging = item
	_drag_value = slider.value


func _on_slider_moved(value: float, item: String) -> void:
	if _dragging == item:
		_drag_value = value


func _on_slider_released(changed: bool, item: String, slider: HSlider) -> void:
	_dragging = ""
	if changed:
		_send_budget(item, roundi(slider.value))
	else:
		_render()


func _send_budget(item: String, value: int) -> void:
	_order({"kind": "budget", "item": item, "value": value})


func _budget_actions(nation: Dictionary) -> void:
	if float(nation.get("debt", 0)) <= 0:
		return
	var routed := exec_command.is_valid()
	_action_button("RepayLoans", "NATION_REPAY_ALL", {"kind": "repayall"}, routed, "NATION_ORDERS_UNAVAILABLE")
	_action_button("DefaultDebt", "NATION_DEFAULT", {}, false, "NATION_DEFAULT_UNAVAILABLE")


func _action_button(node_name: String, key: String, command: Dictionary, enabled: bool, reason_key: String) -> void:
	var button := Button.new()
	button.name = node_name
	button.text = tr(key)
	button.custom_minimum_size = MIN_TOUCH
	button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	button.disabled = not enabled
	if enabled:
		button.pressed.connect(_order.bind(command))
	else:
		button.tooltip_text = tr(reason_key)
		_add_text(_body, node_name + "Reason", tr(reason_key))
	_body.add_child(button)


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


func _rank_row() -> void:
	var rank := _player_rank()
	if rank <= 0:
		_add_text(_body, "RankUnavailable", tr("NATION_RANK_UNAVAILABLE"))
		return
	var ledger: Array = _view.get("ledger", [])
	var total := ledger.size()
	_row("Rank", "NATION_RANK", tr("NATION_RANK_OF") % [_ordinal(rank), total])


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
func _aims() -> void:
	var published: Variant = _view.get("aims")
	var rows: Array = published if published is Array else []
	if rows.is_empty():
		_add_text(_body, "AimsUnavailable", tr("NATION_AIMS_UNAVAILABLE"))
		_add_text(_body, "AimsBridge", tr("NATION_AIMS_BRIDGE"))
		return
	for index in rows.size():
		var aim: Variant = rows[index]
		if not aim is Dictionary:
			continue
		var progress := clampf(float(aim.get("p", 0)), 0.0, 1.0)
		_add_text(_body, "Aim%d" % index, tr("NATION_AIM_ROW") % [aim.get("t", ""), aim.get("now", ""), aim.get("goal", "")])
		_add_text(_body, "AimProgress%d" % index, tr("NATION_AIM_PROGRESS") % floori(progress * 100.0 + 0.5))


func _lookup(category: String, id: String) -> String:
	var key := "NATION_%s_%s" % [category, id.to_upper()]
	var translated := tr(key)
	return tr("NATION_UNAVAILABLE") if translated == key else translated


func _row(node_name: String, key: String, value: String) -> void:
	_add_text(_body, node_name, tr("NATION_ROW") % [tr(key), value])


func _add_text(parent: Control, node_name: String, value: String) -> Label:
	var label := Label.new()
	label.name = node_name
	label.text = value
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	parent.add_child(label)
	return label


func _percent(value: float) -> String:
	return "%d%%" % floori(value * 100.0 + 0.5)


func _people(value: float) -> String:
	if value >= 1_000_000:
		return "%.2fbn" % (value / 1_000_000.0)
	if value >= 10_000:
		return "%.0fM" % (value / 1_000.0)
	if value >= 1_000:
		return "%.1fM" % (value / 1_000.0)
	return "%dk" % floori(value + 0.5)


func _money(value: float) -> String:
	var amount := absf(value)
	var prefix := ("−" if value < 0 else "") + "£"
	if amount >= 10_000_000:
		return prefix + ("%.0fM" % (amount / 1_000_000.0))
	if amount >= 1_000_000:
		return prefix + ("%.1fM" % (amount / 1_000_000.0))
	if amount >= 10_000:
		return prefix + ("%dk" % floori(amount / 1_000.0 + 0.5))
	if amount >= 1_000:
		return prefix + ("%.1fk" % (amount / 1_000.0))
	return prefix + str(floori(amount + 0.5))
