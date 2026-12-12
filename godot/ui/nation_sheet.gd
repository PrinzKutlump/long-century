extends VBoxContainer

const ENGLISH = preload("res://ui/nation_sheet.en.translation")
const MIN_TOUCH := Vector2(44, 44)
const CREDIT_MONTHS := 60

var _view: Dictionary = {}
var _tabs := ButtonGroup.new()
var _title: Label
var _body: VBoxContainer
var _selected := "summary"


func _ready() -> void:
	TranslationServer.add_translation(ENGLISH)
	_title = _add_text(self, "NationName", "")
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
	_render()


func _render() -> void:
	for child in _body.get_children():
		_body.remove_child(child)
		child.queue_free()
	_title.text = str(_view.get("name", ""))
	var nation: Dictionary = _view.get("nation", {})
	if nation.is_empty():
		_add_text(_body, "Unavailable", tr("NATION_UNAVAILABLE"))
		return
	var stats: Dictionary = nation.get("stat", {})
	match _selected:
		"summary":
			_summary(nation, stats)
		"budget":
			_budget(nation, stats)
		"aims":
			_add_text(_body, "AimsUnavailable", tr("NATION_AIMS_UNAVAILABLE"))


func _summary(nation: Dictionary, stats: Dictionary) -> void:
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
	_budget_settings(nation)


func _budget_settings(nation: Dictionary) -> void:
	_add_text(_body, "Rates", tr("NATION_RATES"))
	var taxes: Array = nation.get("tax", [])
	for index in mini(taxes.size(), 3):
		var keys := ["NATION_TAX_POOR", "NATION_TAX_MIDDLE", "NATION_TAX_RICH"]
		_row("TaxRate%d" % index, keys[index], _percent(float(taxes[index])))
	_row("TariffRate", "NATION_TARIFF_RATE", _percent(float(nation.get("tariff", 0))))
	var efficiency: Dictionary = nation.get("eff", {})
	_row("TaxEfficiency", "NATION_TAX_EFFICIENCY", _percent(float(efficiency.get("tax", 0))))
	var spending: Dictionary = nation.get("sp", {})
	for key in ["edu", "adm", "soc", "mil"]:
		_row("Spending_" + key, "NATION_SPEND_" + key.to_upper(), _percent(float(spending.get(key, 0))))
	_row("AdminEfficiency", "NATION_ADMIN_EFFICIENCY", _percent(float(efficiency.get("admin", 0))))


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
