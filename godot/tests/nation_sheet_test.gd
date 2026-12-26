extends SceneTree

const SHELL = preload("res://ui/shell.tscn")
const SHEET = preload("res://ui/nation_sheet.gd")
const FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"
var _failures := 0


func _initialize() -> void:
	create_timer(60.0).timeout.connect(func() -> void:
		push_error("nation_sheet_test timed out")
		quit(1))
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
	await _check_taxes_by_touch(view)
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
	_expect(_tile_matches(sheet, "People", "2.6M"), "JS population")
	_expect(_tile_matches(sheet, "Literacy", "74%"), "JS literacy")
	_expect(_tile_matches(sheet, "AnnualIncome", "£337k"), "JS annual income")
	_expect(_tile_matches(sheet, "Government", "Democracy"), "JS government")
	_expect(_tile_matches(sheet, "Prestige", "10"), "JS prestige")
	_expect(_tile_matches(sheet, "Infamy", "0.0 of 25"), "JS infamy")

	await _open_tab(sheet, "Spending")
	_expect(_row_matches(sheet, "NationName", "Switzerland"), "Title stays on every tab")
	_expect((sheet.find_child("Big", true, false) as Label).text == "+£783", "JS monthly balance")
	_expect(_tile_matches(sheet, "Treasury", "£2.1M"), "JS treasury")
	_expect(_tile_matches(sheet, "Pay", "£1.3k"), "JS pay")
	_expect(_tile_matches(sheet, "Credit", "£0"), "JS debt")
	_expect(_row_matches(sheet, "Spending_edu", "60%"), "JS education spending")
	await _open_tab(sheet, "Taxes")
	_expect(_tile_matches(sheet, "TaxRevenue", "£359"), "JS tax revenue")
	_expect(_tile_matches(sheet, "TariffRevenue", "£1.7k"), "JS tariff revenue")
	_expect(_row_matches(sheet, "TaxRate0", "2%"), "JS tax rate")
	await _wait(3)
	var panel: Rect2 = shell.get_node("Sheet").get_global_rect()
	for part in ["PublicWorksControls", "Owed"]:
		var control := sheet.find_child(part, true, false) as Control
		_expect(control != null and control.get_global_rect().end.x <= panel.end.x,
			"%s ends inside the panel at %s, text %d" % [part, size, font_size])
	for part in ["PublicWorksSlider", "PublicWorksMinus", "PublicWorksPlus"]:
		_expect((sheet.find_child(part, true, false) as Control).size.y >= 48, "%s is at least 48 high" % part)

	var bounds: Rect2 = shell.get_node("Sheet").get_global_rect()
	for tab in ["Summary", "Taxes", "Spending", "Aims"]:
		var button: Button = sheet.find_child(tab, true, false)
		var rect := button.get_global_rect()
		_expect(rect.size.x >= 44 and rect.size.y >= 44, "Tabs meet touch size")
		_expect(rect.position.x >= bounds.position.x and rect.end.x <= bounds.end.x, "Tab fits the shell sheet")
	_expect(sheet.get_global_rect().end.x <= bounds.end.x, "Content fits the shell sheet")

	var aims: Button = sheet.find_child("Aims", true, false)
	aims.pressed.emit()
	_expect(sheet.find_child("AimsUnavailable", true, false) != null, "Aims report missing data explicitly")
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

	_expect(_tile_matches(sheet, "Rank", "2nd of 3"), "Live ledger rank")
	await _open_tab(sheet, "Spending")
	_expect(_tile_matches(sheet, "InterestRate", "3% a year"), "Interest rate from the live rank")
	_expect(_row_matches(sheet, "CreditLock", "Lenders have shut their doors on us until 1941."), "Credit lock from noBorrow")
	_expect(sheet.find_child("BudgetEditsUnavailable", true, false) == null, "Budget edits are routed through the bridge (PLAY4c)")
	var default_button: Button = sheet.find_child("DefaultDebt", true, false)
	_expect(default_button != null and default_button.disabled, "Default is disabled")
	_expect(_row_matches(sheet, "DefaultDebtReason", "Defaulting on the debt is not possible in this version."),
		"Default says why it is disabled")
	var repay: Button = sheet.find_child("RepayLoans", true, false)
	_expect(repay != null and not repay.disabled, "Repay is offered when debt is owed")
	if repay != null:
		repay.pressed.emit()
		await process_frame
	_expect(bridge.commands == [{"kind": "repayall"}], "Repay runs through the campaign bridge")
	_expect(_tile_matches(sheet, "Credit", "£0"), "Repay applies the view returned by the bridge")
	_expect(sheet._status.begins_with("We repaid"), "Bridge result is reported")

	var aims: Button = sheet.find_child("Aims", true, false)
	aims.pressed.emit()
	await process_frame
	_expect(_row_matches(sheet, "Aim0", "Become a Great Power · rank 2 → rank 8 or better"), "Aims come from the bridge")
	_expect(_row_matches(sheet, "AimProgress0", "25% complete"), "Aim progress comes from the bridge")

	var bare := SHEET.new()
	root.add_child(bare)
	var owed := fixture.duplicate(true)
	owed["nation"]["debt"] = 500.0
	bare.set_campaign_view(owed)
	await process_frame
	await _open_tab(bare, "Spending")
	var barred: Button = bare.find_child("RepayLoans", true, false)
	_expect(barred != null and barred.disabled and barred.tooltip_text != "",
		"Without an order route the repay button says why it is disabled")
	sheet.queue_free()
	bare.queue_free()


func _check_taxes_by_touch(view: Dictionary) -> void:
	root.size = Vector2i(915, 412)
	root.content_scale_size = Vector2i(915, 412)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	root.add_child(shell)
	shell.set_campaign_view(view)
	shell.set_sheet_open(true)
	var sheet := SHEET.new()
	sheet.set_campaign_view(view)
	shell.sheet_host.add_child(sheet)
	await _wait(4)
	await _tap(sheet.find_child("Taxes", true, false))
	_expect(_row_matches(sheet, "TariffInterim", "Set the tariff with the slider above."),
		"Taxes tab shows the new tariff sentence")
	_expect(_row_matches(sheet, "BudgetEditsUnavailable", "You cannot change taxes, tariffs or spending here."),
		"Taxes tab shows the new budget sentence")
	shell.free()


## A finger goes down, moves a few points and lifts, as on a phone.
func _tap(button: Control) -> void:
	_expect(button != null, "Button to tap exists")
	if button == null:
		return
	var at := button.get_global_rect().get_center()
	var down := InputEventScreenTouch.new()
	down.position = at
	down.pressed = true
	Input.parse_input_event(down)
	await _wait(2)
	var drag := InputEventScreenDrag.new()
	drag.position = at + Vector2(3, 2)
	drag.relative = Vector2(3, 2)
	Input.parse_input_event(drag)
	await _wait(2)
	var up := InputEventScreenTouch.new()
	up.position = at + Vector2(3, 2)
	up.pressed = false
	Input.parse_input_event(up)
	await _wait(4)


func _wait(frames: int) -> void:
	for index in frames:
		await process_frame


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


func _open_tab(sheet: Control, tab: String) -> void:
	(sheet.find_child(tab, true, false) as Button).pressed.emit()
	await process_frame


func _tile_matches(sheet: Control, tile_name: String, figure: String) -> bool:
	var tile := sheet.find_child(tile_name, true, false) as Control
	return tile != null and (tile.find_child("Figure", true, false) as Label).text == figure


func _row_matches(sheet: Control, row_name: String, value: String) -> bool:
	var label := sheet.find_child(row_name, true, false) as Label
	return label != null and label.text == value

func _expect(condition: bool, description: String) -> void:
	if not condition:
		push_error(description)
		_failures += 1
