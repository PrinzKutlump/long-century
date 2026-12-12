extends SceneTree

const SHELL = preload("res://ui/shell.tscn")
const TRADE = preload("res://ui/trade_sheet.gd")
const RESEARCH = preload("res://ui/research_sheet.gd")
const FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"

var failures: Array[String] = []
var orders: Array[Dictionary] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var view: Variant = JSON.parse_string(FileAccess.get_file_as_string(FIXTURE))
	if not view is Dictionary:
		push_error("Missing or invalid CampaignView fixture")
		quit(1)
		return
	for target in [Vector2i(915, 412), Vector2i(640, 360)]:
		for scale in [1.0, 1.25]:
			await _check_view(view, target, scale)
	for message in failures:
		push_error(message)
	print("Trade and research sheet: %d failures" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_view(view: Dictionary, target: Vector2i, scale: float) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	shell.theme = shell.theme.duplicate()
	shell.theme.default_font_size = roundi(shell.theme.default_font_size * scale)
	viewport.add_child(shell)
	shell.set_sheet_open(true)

	var trade := TRADE.new()
	shell.sheet_host.add_child(trade)
	trade.set_campaign_view(view)
	_expect(trade.get_child(1).text == "Imports £14k a month", "JS imports total")
	_expect(trade.get_child(2).text == "Exports £1.3k a month", "JS exports total")
	_expect(trade.get_child(4).text == "Grain · £4.0k", "JS top import valued at world price")
	_expect(trade.get_child(5).text == "Timber · £2.8k", "JS second import ranked by value")
	_expect(trade.get_child(12).text == "Fabric · £13k", "JS top export valued at world price")
	_expect(trade.get_child(14).text == "Clothes · £1.1k\nTo sphere partner. No tariff.", "JS sphere export threshold")
	await process_frame
	_check_width(trade, target)
	trade.free()

	var research := RESEARCH.new()
	research.exec_command = _record_order
	shell.sheet_host.add_child(research)
	research.set_campaign_view(view)
	_expect(research.get_child(1).text == "Research points 18.8 a month", "JS monthly points")
	_expect(research.get_child(2).text == "Banked 21289 points", "JS banked points")
	_expect(research.get_child(3).text == "Known studies 3 of 69", "JS known studies")
	_expect(research.get_child(5).text == "Queue (0 of 5)", "JS queue capacity")

	var with_queue := view.duplicate(true)
	with_queue.nation.resQ = ["mil_drill", "army_mass"]
	research.set_campaign_view(with_queue)
	_expect(research.get_child(6).text == "1. Post-Napoleonic drill · 400 points", "JS queued study cost")
	_expect(_has_label(research, "Mechanized spinning · 1836 · 400 points · Minister’s pick"), "JS minister's study")
	_expect(_has_label(research, "Private banking · 1836 · Known"), "JS completed study")
	await process_frame
	_check_width(research, target)
	var first_row: HBoxContainer = research.get_child(7)
	var first: Button = first_row.get_child(1)
	var second: Button = first_row.get_child(2)
	_expect(first.disabled and not first.tooltip_text.is_empty(), "First queued study cannot move up")
	_expect(second.size.x >= 44 and second.size.y >= 44, "Order touch target")
	orders.clear()
	second.pressed.emit()
	_expect(orders == [{"kind": "researchQueue", "op": "move", "tech": "mil_drill", "direction": 1}], "ExecCommand order")
	_expect(research.get_node("OrderResult").text == "Queue order updated.", "Order feedback")
	_expect(with_queue.nation.resQ == ["mil_drill", "army_mass"], "CampaignView is read-only")
	viewport.queue_free()


func _check_width(sheet: Control, target: Vector2i) -> void:
	var bounds := Rect2(Vector2.ZERO, Vector2(target))
	var rect := sheet.get_global_rect()
	_expect(rect.position.x >= 0 and rect.end.x <= bounds.end.x, "%s horizontal fit" % target)
	for row: Control in sheet.get_children():
		_expect(row.get_global_rect().end.x <= rect.end.x, "%s row horizontal fit" % target)


func _has_label(sheet: Control, expected: String) -> bool:
	for child in sheet.get_children():
		if child is Label and child.text == expected:
			return true
	return false


func _record_order(order: Dictionary) -> Dictionary:
	orders.append(order)
	return {"ok": true, "txt": "Queue order updated."}


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
