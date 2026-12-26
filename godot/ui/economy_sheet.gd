extends VBoxContainer

const MIN_TOUCH := Vector2(44, 44)
const MARKETS = preload("res://ui/markets_list.gd")

## N27 (#2316): the shell listens and opens the page asked for (Build from a short good's card).
signal page_requested(page: String)

var exec_command: Callable
var _result: Label


func set_campaign_view(view: Dictionary) -> void:
	for child in get_children():
		remove_child(child)
		child.queue_free()
	_result = null

	var nation: Dictionary = view.get("nation", {})
	if nation.is_empty():
		_add_line("The economy")
		_add_line("The economy is unavailable.")
		return
	var markets := MARKETS.new()
	markets.name = "Markets"
	markets.build_requested.connect(func(_good: String) -> void: page_requested.emit("build"))
	add_child(markets)
	markets.setup(view)
	_add_line("The economy")
	var stats: Dictionary = nation.get("stat", {})
	var workers: Dictionary = stats.get("N", {})
	_add_line("Summary")
	_add_row("NationalIncome", "National income a year: " + money_text(float(stats.get("gdp", 0.0)) * 12.0))
	_add_row("CapitalToInvest", "Capital to invest: " + money_text(float(nation.get("inv", 0.0))))
	_add_row("Imports", "Imports a month: " + money_text(float(stats.get("imp", 0.0))))
	_add_row("Exports", "Exports a month: " + money_text(float(stats.get("exp", 0.0))))
	_add_row("FactoryWorkers", "Factory workers: " + people_text(float(workers.get("CRA", 0.0))))
	_add_row("Immigrants", "Immigrants: " + people_text(float(stats.get("immig", 0.0))))
	_add_line("Finances")
	_add_row("Interest", "Interest paid: " + money_text(float(stats.get("interest", 0.0))))
	_add_row("DebtChange", "Net change in debt: " + money_text(float(stats.get("debtChange", 0.0))))
	_add_row("DividendsIn", "Foreign dividends received: " + money_text(float(stats.get("dividendsIn", 0.0))))
	_add_row("DividendsOut", "Dividends remitted abroad: " + money_text(float(stats.get("dividendsOut", 0.0))))
	var debt := float(nation.get("debt", 0.0))
	var credit := maxf(500.0, float(stats.get("inc", 0.0)) * 60.0)
	_add_row("Debt", "Debt: %s of %s" % [money_text(debt), money_text(credit)])
	if debt > 0.0:
		var repay := Button.new()
		repay.name = "RepayAll"
		repay.text = "Repay all loans"
		repay.custom_minimum_size = MIN_TOUCH
		repay.pressed.connect(func() -> void: _order({"kind": "repayall"}))
		add_child(repay)
	_add_line("Trade")
	_add_row("ImportPolicy", "Import policy: " + _import_policy(nation))


func _order(command: Dictionary) -> void:
	if not exec_command.is_valid():
		_show_result("Campaign orders are unavailable.")
		return
	var result: Variant = exec_command.call(command)
	if result is Dictionary:
		_show_result(str(result.get("txt", result.get("why", "Order sent."))))
	else:
		_show_result("Order sent.")


func _show_result(value: String) -> void:
	if _result == null or not is_instance_valid(_result):
		_result = _add_row("OrderResult", value)
	else:
		_result.text = value


func _import_policy(nation: Dictionary) -> String:
	match str(nation.get("importPolicy", "balanced")):
		"industry":
			return "Industry first"
		"essentials":
			return "Essentials first"
		_:
			return "Balanced"


static func money_text(value: float) -> String:
	var amount := absf(value)
	var prefix := ("−" if value < 0.0 else "") + "£"
	if amount >= 1_000_000.0:
		return prefix + (("%.0fM" % (amount / 1_000_000.0)) if amount >= 10_000_000.0
			else ("%.1fM" % (amount / 1_000_000.0)))
	if amount >= 10_000.0:
		return prefix + "%dk" % floori(amount / 1_000.0 + 0.5)
	if amount >= 1_000.0:
		return prefix + "%.1fk" % (amount / 1_000.0)
	return prefix + str(floori(amount + 0.5))


static func people_text(value: float) -> String:
	if value >= 1_000_000.0:
		return "%.2fbn" % (value / 1_000_000.0)
	if value >= 1_000.0:
		return (("%.0fM" % (value / 1_000.0)) if value >= 10_000.0 else ("%.1fM" % (value / 1_000.0)))
	return "%dk" % floori(value + 0.5)


func _add_row(node_name: String, value: String) -> Label:
	var label := Label.new()
	label.name = node_name
	label.text = value
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	add_child(label)
	return label


func _add_line(value: String) -> void:
	_add_row(value.validate_node_name(), value)
