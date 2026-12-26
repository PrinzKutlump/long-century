extends SceneTree

const SHELL = preload("res://ui/shell.tscn")
const SHEET = preload("res://ui/economy_sheet.gd")
const BUILD_PLACES = preload("res://ui/build_places.gd")
const T = preload("res://ui/kit/tokens.gd")
const ENGLISH = preload("res://ui/strings.en.translation")
const FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"

var failures: Array[String] = []


func _initialize() -> void:
	create_timer(90.0).timeout.connect(func() -> void:
		push_error("economy_sheet_test timed out")
		quit(1))
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	var view: Variant = JSON.parse_string(FileAccess.get_file_as_string(FIXTURE))
	if not view is Dictionary or not view.has("nation"):
		push_error("The CampaignView fixture could not be read")
		quit(1)
		return
	for target in [Vector2i(915, 412), Vector2i(640, 360)]:
		for text_scale in [1.0, 1.25]:
			await _check_layout(target, text_scale, view)
	_check_repay_order()
	_check_markets()
	await _check_build_touch(view)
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
	_check_markets_without_base(sheet, context, nation)

	var bounds: Rect2 = shell.get_node("Sheet").get_global_rect()
	var stack: Array[Node] = [sheet]
	while not stack.is_empty():
		var node: Node = stack.pop_back()
		if node is Control:
			_expect((node as Control).get_global_rect().end.x <= bounds.end.x, context + ": " + node.name)
		for child in node.get_children():
			stack.append(child)
	viewport.queue_free()


## The old fixture has no world.base: every good still shows its price and its need,
## without the 1836 bar and comparison, and short goods still offer Build.
func _check_markets_without_base(sheet: Control, context: String, nation: Dictionary) -> void:
	var markets := sheet.find_child("Markets", true, false)
	_expect(markets != null, context + ": markets list")
	if markets == null:
		return
	var cards: Array = markets.get_children()
	_expect(cards.size() == 31, context + ": 31 priced goods, got %d" % cards.size())
	_expect(cards.size() > 0 and str(cards[0].name) == "Good_cotton",
		context + ": the least met good stands first, got " + (str(cards[0].name) if cards.size() > 0 else "none"))
	_expect(sheet.find_child("Vs1836", true, false) == null, context + ": no 1836 part without world.base")
	_expect(sheet.find_child("Bar", true, false) == null, context + ": no price bar without world.base")
	_expect(_card_row(sheet, "grain", "Name") == "Grain · £1.26", context + ": grain price")
	_expect(_card_row(sheet, "grain", "Note") == tr("N27_ENOUGH"), context + ": grain need met")
	_expect(_card_row(sheet, "cotton", "Note") == tr("N27_SHORT") % 0, context + ": cotton need met")
	var short_goods := 0
	var fill: Variant = nation.get("fill", {})
	if fill is Dictionary:
		for good: String in fill:
			if (fill as Dictionary)[good] is float or (fill as Dictionary)[good] is int:
				short_goods += 1 if float((fill as Dictionary)[good]) < 0.95 else 0
	var builds: Array = sheet.find_children("Build_*", "Button", true, false)
	_expect(builds.size() == short_goods,
		context + ": every short good offers Build, got %d for %d" % [builds.size(), short_goods])
	_expect(sheet.find_child("Build_grain", true, false) == null, context + ": met good offers no Build")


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


## A live view carries world.base: prices stand against 1836, short goods first.
func _check_markets() -> void:
	var view := {
		"nation": {"stat": {"inc": 1000.0, "gdp": 100.0}, "debt": 0.0, "inv": 0.0,
			"fill": {"cotton": 0.6, "grain": 1.0, "wool": 1.0}},
		"world": {"price": {"grain": 2.3, "cotton": 1.0, "wool": 0.5},
			"base": {"grain": 2.0, "cotton": 2.5, "wool": 2.5}},
	}
	var sheet := SHEET.new()
	root.add_child(sheet)
	sheet.set_campaign_view(view)
	var markets := sheet.find_child("Markets", true, false)
	var cards: Array = markets.get_children()
	_expect(cards.size() == 3, "three priced goods, got %d" % cards.size())
	if cards.size() != 3:
		sheet.free()
		return
	_expect(str(cards[0].name) == "Good_cotton", "the least met good stands first, got " + str(cards[0].name))
	_expect(str(cards[1].name) == "Good_grain", "the dearest against 1836 follows, got " + str(cards[1].name))
	_expect(str(cards[2].name) == "Good_wool", "the cheapest against 1836 comes last, got " + str(cards[2].name))
	_expect(_card_row(sheet, "cotton", "Note") == "We are short: 60% of the need is met.", "cotton need met")
	var build: Button = sheet.find_child("Build_cotton", true, false)
	_expect(build != null, "short good offers Build")
	_expect(build != null and build.custom_minimum_size.y >= 48.0, "Build is 48 high")
	_expect(sheet.find_child("Build_grain", true, false) == null, "met good offers no Build")
	_expect(_card_row(sheet, "grain", "Name") == "Grain · £2.30", "grain price")
	_expect(_card_row(sheet, "grain", "Note") == "Enough for now.", "grain need met")
	_expect(_vs(sheet, "grain") == "+15% on 1836", "grain against 1836")
	_expect(_vs_color(sheet, "grain") == T.BAD, "dearer by 5% or more is red")
	_expect(_bar_share(sheet, "grain") == 0.575, "the bar holds 1836 at half full")
	_expect(_vs(sheet, "wool") == "−80% on 1836", "wool against 1836")
	_expect(_vs_color(sheet, "wool") == T.GOOD, "cheaper by 5% or more is green")
	_expect(_vs_color(sheet, "cotton") == T.GOOD, "cotton against 1836 is green too")
	sheet.free()


## Build by finger on a real shell opens the Build page.
func _check_build_touch(view: Dictionary) -> void:
	root.size = Vector2i(915, 412)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	root.add_child(shell)
	shell.set_process(false)
	await process_frame
	shell.call("set_campaign_view", view)
	await process_frame
	shell.call("open_campaign_page", "eco")
	await process_frame
	await process_frame
	var build: Button = shell.find_child("Build_cotton", true, false)
	_expect(build != null and build.is_visible_in_tree(), "a short good shows a Build button")
	if build != null:
		await _tap(build)
	var page: Object = shell.get("_campaign_page")
	_expect(page != null and page.get_script() == BUILD_PLACES, "tapping Build by finger opens the Build page")
	shell.queue_free()


func _tap(control: Control) -> void:
	await _frames(2)
	var at := root.get_final_transform() * (control.get_global_transform_with_canvas() * (control.size / 2.0))
	for down: bool in [true, false]:
		var touch := InputEventScreenTouch.new()
		touch.pressed = down
		touch.position = at
		Input.parse_input_event(touch)
		await process_frame
	await _frames(3)


func _frames(count: int) -> void:
	for i in count:
		await process_frame


func _card(sheet: Control, good: String) -> Control:
	return sheet.find_child("Good_" + good, true, false)


func _card_row(sheet: Control, good: String, node_name: String) -> String:
	var card := _card(sheet, good)
	if card == null:
		return ""
	var label := card.find_child(node_name, true, false) as Label
	return "" if label == null else label.text


func _vs(sheet: Control, good: String) -> String:
	return _card_row(sheet, good, "Vs1836")


func _vs_color(sheet: Control, good: String) -> Color:
	var label := _card(sheet, good).find_child("Vs1836", true, false) as Label
	return label.get_theme_color("font_color")


func _bar_share(sheet: Control, good: String) -> float:
	var bar := _card(sheet, good).find_child("Bar", true, false)
	return float(bar.get("share")) if bar != null else -1.0


func _row(sheet: Control, node_name: String, value: String) -> bool:
	var label := sheet.find_child(node_name, true, false) as Label
	return label != null and label.text == value


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
