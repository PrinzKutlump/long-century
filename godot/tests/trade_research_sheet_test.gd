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
	_check_world_prices(view)
	_check_research_previews(view)
	_check_order_routing(view)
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
	_expect(_has_plain(trade, "Imports: £14k"), "JS imports total")
	_expect(_has_plain(trade, "Exports: £1.3k"), "JS exports total")
	_expect(_flow_rows(trade).slice(0, 2) == ["Grain £4.0k", "Timber £2.8k"], "JS imports ranked by value")
	_expect(_flow_rows(trade).has("Fabric £13k"), "JS top export valued at world price")
	_expect(_flow_rows(trade).has("Clothes £1.1k To sphere partner. No tariff."), "JS sphere export threshold")
	await process_frame
	_check_width(trade, target)
	trade.free()

	var research := RESEARCH.new()
	research.configure(Callable(), _record_order)
	shell.sheet_host.add_child(research)
	research.set_campaign_view(view)
	_expect(research.get_child(1).text == "Research points 18.8 a month", "JS monthly points")
	_expect(research.get_child(2).text == "Banked 21289 points", "JS banked points")
	_expect(research.get_child(3).text == "Known studies 3 of 69", "JS known studies")
	_expect(research.get_child(6).text == "Queue (0 of 5)", "JS queue capacity")
	_expect(_has_label(research, "Mechanized spinning · fac +10% · 1836 · 400 points · Minister’s pick"),
		"JS minister's study with its effect preview")
	_expect(_has_label(research, "Private banking · tax +5%, inv +10% · 1836 · Known"),
		"JS completed study with its effect preview")
	_expect(_has_label(research, "Post-Napoleonic drill · atk +10% · 1836 · 400 points"),
		"JS available study with its effect preview")

	var with_queue := view.duplicate(true)
	with_queue.nation.resQ = ["mil_drill", "army_mass"]
	research.set_campaign_view(with_queue)
	_expect(research.get_child(7).text == "1. Post-Napoleonic drill · atk +10% · 400 points", "JS queued study")
	await process_frame
	_check_width(research, target)
	var first_row: HBoxContainer = research.get_child(8)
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


func _check_world_prices(view: Dictionary) -> void:
	var changed := view.duplicate(true)
	changed["world"]["price"]["grain"] = 2.0
	var trade := TRADE.new()
	root.add_child(trade)
	trade.set_campaign_view(changed)
	_expect(_flow_rows(trade)[0] == "Grain £6.4k", "World price drives the import total")
	var pending := view.duplicate(true)
	pending["nation"].erase("_tIm")
	trade.set_campaign_view(pending)
	_expect(_has_text_anywhere(trade, "Trade figures appear after the next month."),
		"Missing trade figures wait for the next month")
	trade.free()


func _check_research_previews(view: Dictionary) -> void:
	var current := view.duplicate(true)
	current["nation"]["res"] = "mil_drill"
	current["nation"]["rp"] = 120
	var research := RESEARCH.new()
	research.configure(_preview_cost, Callable())
	root.add_child(research)
	research.set_campaign_view(current)
	_expect(_has_label(research, "Under way Post-Napoleonic drill"), "Current study comes from the view")
	_expect(_has_label(research, "atk +10%"), "Current study shows its JS effect preview")
	_expect(_has_label(research, "Progress 120 of 500"), "Preview sets the live study cost")
	_expect(_has_label(research, "About 21 months at this pace."), "Months left use the live cost")
	var queued := view.duplicate(true)
	queued["nation"]["resQ"] = ["mil_drill"]
	research.configure(_preview_cost, Callable())
	research.set_campaign_view(queued)
	_expect(_has_label(research, "1. Post-Napoleonic drill · atk +10% · 500 points"),
		"Queue row shows the preview cost")
	research.configure(Callable(), Callable())
	research.set_campaign_view(queued)
	_expect(_has_label(research, "1. Post-Napoleonic drill · atk +10% · 400 points"),
		"Without a preview the view cost stands")
	research.free()


func _check_order_routing(view: Dictionary) -> void:
	var research := RESEARCH.new()
	research.configure(_preview_cost, _record_order)
	root.add_child(research)
	orders.clear()
	research.set_campaign_view(view)
	var start: Button = research.get_child(5).get_child(0)
	_expect(start.text == "Start Mechanized spinning", "Idle screen offers the minister's pick")
	start.pressed.emit()
	_expect(orders == [{"kind": "research", "tech": "mech_spin"}], "The pick goes through ExecCommand")
	_expect(research.get_node("OrderResult").text == "Queue order updated.", "Order feedback")
	_expect(view.nation.res == null and view.nation.resQ.is_empty(), "The fixture view is unchanged")
	var missing := RESEARCH.new()
	root.add_child(missing)
	missing.set_campaign_view(view)
	var disabled: Button = missing.get_child(5).get_child(0)
	_expect(disabled.disabled and disabled.tooltip_text == "Research orders are unavailable in this campaign view.",
		"Without a command adapter an order says why it is disabled")
	missing.free()
	research.free()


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


## Each trade row as "good value [note]", in screen order.
func _flow_rows(page: Node) -> Array:
	var rows: Array = []
	for row: Node in page.find_children("*", "HBoxContainer", true, false):
		if not row.has_meta("plain"):
			continue
		var texts: Array = row.find_children("*", "Label", true, false).map(func(l: Label) -> String: return l.text)
		if texts.size() == 3:
			texts = [texts[0], texts[2], texts[1]]
		rows.append(" ".join(PackedStringArray(texts)))
	return rows


func _has_plain(page: Node, value: String) -> bool:
	return page.find_children("*", "Control", true, false).any(
		func(node: Node) -> bool: return str(node.get_meta("plain", "")) == value)


func _has_text_anywhere(page: Node, value: String) -> bool:
	return page.find_children("*", "Label", true, false).any(func(l: Label) -> bool: return l.text == value)


func _preview_cost(tech: String) -> Dictionary:
	if tech == "mil_drill":
		return {"ok": true, "cost": 500}
	return {"ok": false}


func _record_order(order: Dictionary) -> Dictionary:
	orders.append(order)
	return {"ok": true, "txt": "Queue order updated."}


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
