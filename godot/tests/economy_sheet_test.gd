extends SceneTree

const SHELL = preload("res://ui/shell.tscn")
const SHEET = preload("res://ui/economy_sheet.gd")
const FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"

var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var view: Variant = JSON.parse_string(FileAccess.get_file_as_string(FIXTURE))
	if not view is Dictionary or not view.has("nation"):
		push_error("The CampaignView fixture could not be read")
		quit(1)
		return
	for target in [Vector2i(915, 412), Vector2i(640, 360)]:
		for text_scale in [1.0, 1.25]:
			await _check_layout(target, text_scale, view)
	_check_repay_order()
	for failure in failures:
		push_error(failure)
	print("Economy sheet: %d failures" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_layout(target: Vector2i, text_scale: float, view: Dictionary) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	shell.theme = shell.theme.duplicate()
	shell.theme.default_font_size = roundi(shell.theme.default_font_size * text_scale)
	viewport.add_child(shell)
	shell.set_sheet_open(true)
	var sheet := SHEET.new()
	shell.sheet_host.add_child(sheet)
	sheet.set_campaign_view(view)
	await process_frame
	await process_frame

	var context := "%s at %d%% text" % [target, roundi(text_scale * 100)]
	var nation: Dictionary = view["nation"]
	var stats: Dictionary = nation.get("stat", {})
	var workers: Dictionary = stats.get("N", {})
	_expect(_row(sheet, "NationalIncome", "National income a year: " + SHEET.money_text(float(stats.get("gdp", 0.0)) * 12.0)), context + ": income")
	_expect(_row(sheet, "CapitalToInvest", "Capital to invest: " + SHEET.money_text(float(nation.get("inv", 0.0)))), context + ": capital")
	_expect(_row(sheet, "Imports", "Imports a month: " + SHEET.money_text(float(stats.get("imp", 0.0)))), context + ": imports")
	_expect(_row(sheet, "Exports", "Exports a month: " + SHEET.money_text(float(stats.get("exp", 0.0)))), context + ": exports")
	_expect(_row(sheet, "FactoryWorkers", "Factory workers: " + SHEET.people_text(float(workers.get("CRA", 0.0)))), context + ": workers")
	_expect(_row(sheet, "Immigrants", "Immigrants: " + SHEET.people_text(float(stats.get("immig", 0.0)))), context + ": immigrants")
	_expect(_row(sheet, "Interest", "Interest paid: " + SHEET.money_text(float(stats.get("interest", 0.0)))), context + ": interest")
	_expect(_row(sheet, "DividendsOut", "Dividends remitted abroad: " + SHEET.money_text(float(stats.get("dividendsOut", 0.0)))), context + ": dividends")
	var credit := maxf(500.0, float(stats.get("inc", 0.0)) * 60.0)
	_expect(_row(sheet, "Debt", "Debt: %s of %s" % [SHEET.money_text(float(nation.get("debt", 0.0))), SHEET.money_text(credit)]), context + ": debt")

	var bounds: Rect2 = shell.get_node("Sheet").get_global_rect()
	var stack: Array[Node] = [sheet]
	while not stack.is_empty():
		var node: Node = stack.pop_back()
		if node is Control:
			_expect((node as Control).get_global_rect().end.x <= bounds.end.x, context + ": " + node.name)
		for child in node.get_children():
			stack.append(child)
	viewport.queue_free()


func _check_repay_order() -> void:
	var nation := {"stat": {"inc": 1000.0, "gdp": 100.0}, "debt": 500.0, "inv": 0.0}
	var sheet := SHEET.new()
	var sent: Array[Dictionary] = []
	root.add_child(sheet)
	sheet.exec_command = func(command: Dictionary) -> Dictionary:
		sent.append(command.duplicate())
		return {"ok": true, "txt": "We repaid £500 of our debt."}
	sheet.set_campaign_view({"nation": nation})
	var repay: Button = sheet.find_child("RepayAll", true, false)
	_expect(repay != null, "repay button is shown while a debt is owed")
	repay.pressed.emit()
	_expect(sent == [{"kind": "repayall"}], "repay goes through the command callable")
	_expect(_row(sheet, "OrderResult", "We repaid £500 of our debt."), "engine answer is shown")

	sheet.exec_command = func(_command: Dictionary) -> Dictionary:
		return {"ok": false, "why": "We owe nothing to our creditors."}
	repay.pressed.emit()
	_expect(_row(sheet, "OrderResult", "We owe nothing to our creditors."), "refusal is shown")
	sheet.free()


func _row(sheet: Control, node_name: String, value: String) -> bool:
	var label := sheet.find_child(node_name, true, false) as Label
	return label != null and label.text == value


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
