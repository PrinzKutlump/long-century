extends SceneTree

const SHELL = preload("res://ui/shell.tscn")
const SHEET = preload("res://ui/nation_sheet.gd")
const FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"
var _failures := 0


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var view: Variant = JSON.parse_string(FileAccess.get_file_as_string(FIXTURE))
	if not view is Dictionary:
		push_error("Missing or invalid CampaignView fixture")
		quit(1)
		return
	for size in [Vector2i(915, 412), Vector2i(640, 360)]:
		for font_size in [16, 20]:
			await _check(view, size, font_size)
	await _check_formed(view)
	await _check_bridge(view)
	print("Nation sheet: %d failures" % _failures)
	quit(0 if _failures == 0 else 1)


func _check(view: Dictionary, size: Vector2i, font_size: int) -> void:
	var viewport := SubViewport.new()
	viewport.size = size
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	shell.theme = shell.theme.duplicate()
	shell.theme.default_font_size = font_size
	viewport.add_child(shell)
	shell.set_campaign_view(view)
	shell.set_sheet_open(true)

	var sheet := SHEET.new()
	sheet.set_campaign_view(view)
	shell.sheet_host.add_child(sheet)
	await process_frame

	_expect(_row_matches(sheet, "NationName", "Switzerland"), "JS nation title")
	_expect(_flag_matches(sheet, "SWI"), "Nation sheet shows the country flag")
	_expect(_flag_matches(shell, "SWI"), "Top bar shows the player flag")
	for row in [["People", "People · 2.6M"], ["Literacy", "Literacy · 74%"], ["AnnualIncome", "National income a year · £337k"],
			["Government", "Government · Democracy"], ["Prestige", "Prestige · 10"], ["Infamy", "Infamy · 0.0 of 25"],
			["Balance", "Monthly balance · +£783"], ["Treasury", "Treasury · £2.1M"], ["Taxes", "Taxes · £359"],
			["Tariffs", "Tariffs · £1.7k"], ["Pay", "Pay · £1.3k"], ["Credit", "Debt · £0 of £125k"]]:
		_expect(_row_matches(sheet, row[0], row[1]), "JS %s" % row[0])
	_expect(_row_matches(sheet, "TaxRate0Value", "2%"), "JS tax rate")
	_expect(_row_matches(sheet, "Spending_eduValue", "60%"), "JS education spending")

	var bounds: Rect2 = shell.get_node("Sheet").get_global_rect()
	for jump in ["JumpState", "JumpBudget", "JumpTaxes", "JumpSpending"]:
		var button: Button = sheet.find_child(jump, true, false)
		var rect := button.get_global_rect()
		_expect(rect.size.x >= 44 and rect.size.y >= 44, "Jump pills meet touch size")
		_expect(rect.position.x >= bounds.position.x and rect.end.x <= bounds.end.x, "Jump pill fits the shell sheet")
	_expect(sheet.get_global_rect().end.x <= bounds.end.x, "Content fits the shell sheet")

	viewport.queue_free()


func _check_formed(fixture: Dictionary) -> void:
	var view := fixture.duplicate(true)
	view["nation"]["formed"] = "GER"
	var sheet := SHEET.new()
	root.add_child(sheet)
	sheet.set_campaign_view(view)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	root.add_child(shell)
	shell.set_campaign_view(view)
	await process_frame
	_expect(_flag_matches(sheet, "GER"), "Formed nation shows the formed flag")
	_expect(_flag_matches(shell, "GER"), "Top bar follows the formed tag")
	view["nation"]["formed"] = "ZZZ"
	sheet.set_campaign_view(view)
	await process_frame
	_expect(_flag_matches(sheet, ""), "Missing flag art is left blank")
	sheet.queue_free()
	shell.queue_free()


func _flag_matches(root: Node, tag: String) -> bool:
	var rect := root.get_node_or_null("TopStrip/Gauges/Flag") as TextureRect
	if rect == null:
		rect = root.find_child("NationFlag", true, false) as TextureRect
	if rect == null:
		return false
	if tag.is_empty():
		return rect.texture == null
	return rect.texture != null and rect.texture.resource_path.ends_with(tag + ".svg")


func _check_bridge(fixture: Dictionary) -> void:
	var view := fixture.duplicate(true)
	view["ledger"] = [
		{"tag": "GBR", "name": "United Kingdom", "rank": 1},
		{"tag": "SWI", "name": "Switzerland", "rank": 2},
		{"tag": "FRA", "name": "France", "rank": 3},
	]
	view["aims"] = [
		{"t": "Become a Great Power", "now": "rank 2", "goal": "rank 8 or better", "p": 0.25},
	]
	view["nation"]["debt"] = 1000.0
	view["nation"]["noBorrow"] = 1250.0
	var bridge := Bridge.new(view)
	var sheet := SHEET.new()
	root.add_child(sheet)
	sheet.configure_bridge(bridge)
	sheet.set_campaign_view(bridge.view)
	await process_frame

	_expect(_row_matches(sheet, "Rank", "Rank · 2nd of 3"), "Live ledger rank")
	_expect(_row_matches(sheet, "InterestRate", "Interest rate · 3% a year"), "Interest rate from the live rank")
	_expect(_row_matches(sheet, "CreditLock", "Lenders have shut their doors on us until 1941."), "Credit lock from noBorrow")
	_expect(sheet.find_child("BudgetEditsUnavailable", true, false) == null, "Budget edits are routed through the bridge (PLAY4c)")
	var default_button: Button = sheet.find_child("DefaultDebt", true, false)
	_expect(default_button != null and default_button.disabled, "Default is disabled")
	_expect(_row_matches(sheet, "DefaultDebtReason", "Defaulting on the debt has no campaign order yet."),
		"Default says why it is disabled")
	var repay: Button = sheet.find_child("RepayLoans", true, false)
	_expect(repay != null and not repay.disabled, "Repay is offered when debt is owed")
	if repay != null:
		repay.pressed.emit()
		await process_frame
	_expect(bridge.commands == [{"kind": "repayall"}], "Repay runs through the campaign bridge")
	_expect(_row_matches(sheet, "Credit", "Debt · £0 of £125k"), "Repay applies the view returned by the bridge")
	_expect(sheet._status.begins_with("We repaid"), "Bridge result is reported")

	_expect(_row_matches(sheet, "Aim0", "Become a Great Power · 25%"), "Aims come from the bridge")
	_expect(_row_matches(sheet, "AimGoal0", "rank 2 → rank 8 or better"), "Aim goal comes from the bridge")

	var bare := SHEET.new()
	root.add_child(bare)
	var owed := fixture.duplicate(true)
	owed["nation"]["debt"] = 500.0
	bare.set_campaign_view(owed)
	await process_frame
	var barred: Button = bare.find_child("RepayLoans", true, false)
	_expect(barred != null and barred.disabled and barred.tooltip_text != "",
		"Without an order route the repay button says why it is disabled")
	sheet.queue_free()
	bare.queue_free()


class Bridge:
	var view: Dictionary
	var commands: Array[Dictionary] = []

	func _init(initial: Dictionary) -> void:
		view = initial.duplicate(true)

	func apply(command: Dictionary) -> Dictionary:
		commands.append(command)
		if command.get("kind") == "repayall":
			view["nation"]["debt"] = 0.0
			return {"ok": true, "txt": "We repaid £1.0k of our debt.", "view": view}
		return {"ok": false, "why": "Unknown campaign order.", "view": view}


## A text line says it; a tile, fact or gauge keeps "name · figure" in its plain meta.
func _row_matches(sheet: Control, row_name: String, value: String) -> bool:
	var node := sheet.find_child(row_name, true, false)
	if node is Label:
		return (node as Label).text == value
	return node != null and str(node.get_meta("plain", "")) == value


func _expect(condition: bool, description: String) -> void:
	if not condition:
		push_error(description)
		_failures += 1
