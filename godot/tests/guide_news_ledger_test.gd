extends SceneTree

const SHELL = preload("res://ui/shell.tscn")
const PAGES := [
	preload("res://ui/guide.gd"), preload("res://ui/news.gd"), preload("res://ui/ledger_page.gd"),
]
const FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"
const TITLES := ["The Guide", "The chronicle", "The ledger"]
# The screen-data shape produced by CampaignView.ToScreenData and CampaignNewsView at month 1200.
# The JS answer-key fixture cannot carry news: reports, battles and rankings are live bridge blocks.
const LIVE_BRIDGE_VIEW := {
	"month": 1200, "country": "SWI", "name": "Switzerland", "treasury": 2082304.3600675007,
	"decision": null,
	"reports": [
		{"month": 1200, "category": "economy", "text": "Swiss mills are expanding."},
		{"month": 1199, "category": "war", "text": "The Alpine war has ended."},
	],
	"battles": [
		{"name": "Battle of Zurich", "winner": "Switzerland", "loser": "Austria",
			"winner_losses": 1200, "loser_losses": 3400},
	],
	"ledger": [
		{"tag": "FRA", "name": "France", "rank": 1},
		{"tag": "SWI", "name": "Switzerland", "rank": 3},
	],
}

var _fixture: Dictionary
var _failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	_fixture = JSON.parse_string(FileAccess.get_file_as_string(FIXTURE))
	for target: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		for scale_factor: float in [1.0, 1.25]:
			await _check_layout(target, scale_factor)
		_check_live_campaign_pages(target)
	for failure in _failures:
		push_error(failure)
	print("Guide, news and ledger: %d layout failures" % _failures.size())
	quit(0 if _failures.is_empty() else 1)


func _check_live_campaign_pages(target: Vector2i) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	viewport.add_child(shell)
	shell.set_campaign_view(LIVE_BRIDGE_VIEW.duplicate(true))
	var rail_menu: Button = shell.get_node("TopStrip/Gauges/Menu")
	_expect(rail_menu.tooltip_text == tr("UI_MENU"), "menu label does not use the string table")
	rail_menu.pressed.emit()
	var menu: GridContainer = shell.sheet_host.get_child(0)
	_expect(menu.get_child_count() == 16, "campaign menu is missing a page")
	var keys := ["GN_DISPATCHES", "GN_GUIDE", "GN_CHRONICLE", "GN_LEDGER"]
	for index in keys.size():
		_expect(menu.get_child(9 + index).text == tr(keys[index]), "menu label %d does not use the string table" % index)
	menu.get_child(11).pressed.emit()
	_expect(_labels(shell.sheet_host).has("Swiss mills are expanding."), "live report is missing from the chronicle")
	_expect(_labels(shell.sheet_host).has("Battle of Zurich"), "live battle is missing from the chronicle")
	var battle: Dictionary = LIVE_BRIDGE_VIEW["battles"][0]
	var result: Array = [battle["winner"], battle["loser"], battle["winner_losses"], battle["loser_losses"]]
	_expect(_labels(shell.sheet_host).has(tr("GN_BATTLE_RESULT") % result), "live battle result is missing")
	var news: VBoxContainer = shell.sheet_host.get_child(0)
	for label in news.find_children("*", "Label", true, false):
		if label.is_visible_in_tree():
			_expect(label.get_global_rect().end.x <= target.x, "%s live text overruns %s" % [target, label.text])
	news._filters.select(2)
	news._filters.item_selected.emit(2)
	_expect(not _labels(news).has("Swiss mills are expanding."), "the war filter kept an economy report")
	_expect(_labels(news).has("The Alpine war has ended."), "the war filter hid a war report")
	shell.open_campaign_page("ledger")
	_expect(_buttons(shell.sheet_host).has("France · 1"), "live top rank is missing from the ledger")
	_expect(_buttons(shell.sheet_host).has("Switzerland · 3"), "live player rank is missing from the ledger")
	var ledger: VBoxContainer = shell.sheet_host.get_child(0)
	_expect(ledger._sort_control.item_count == 1 and ledger._sort_control.get_item_text(0) == tr("GN_RANK"),
		"the ledger offers a column the live view does not carry")
	shell.open_campaign_page("guide")
	_expect(_labels(shell.sheet_host).has(tr("GN_GUIDE")), "guide page does not use the string table")
	shell.open_campaign_page("dispatches")
	_expect(_labels(shell.sheet_host).has("Swiss mills are expanding."), "dispatch route lost the live reports")
	var refreshed: Dictionary = LIVE_BRIDGE_VIEW.duplicate(true)
	refreshed["ledger"] = [{"tag": "SWI", "name": "Switzerland", "rank": 2}]
	refreshed["reports"].append({"month": 1201, "category": "politics", "text": "A fresh dispatch."})
	shell.open_campaign_page("ledger")
	shell.set_campaign_view(refreshed)
	_expect(_buttons(shell.sheet_host).has("Switzerland · 2"), "an open page did not take the live view")
	shell.open_campaign_page("news")
	_expect(_labels(shell.sheet_host).has("A fresh dispatch."), "the chronicle did not take the live view")
	viewport.queue_free()


func _check_layout(target: Vector2i, scale_factor: float) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	shell.theme = shell.theme.duplicate()
	shell.theme.default_font_size = roundi(shell.theme.default_font_size * scale_factor)
	viewport.add_child(shell)
	shell.set_campaign_view({
		"month": 25,
		"reports": [{"month": 25, "category": "economy", "text": "Mills are expanding."}],
		"ledger": [{"name": "Switzerland", "tag": "SWI", "rank": 3}],
	})
	shell.get_node("TopStrip/Gauges/Menu").pressed.emit()
	var menu: GridContainer = shell.sheet_host.get_child(0)
	_expect(menu.get_child_count() == 16, "campaign menu is missing a page")
	menu.get_child(11).pressed.emit()
	_expect(_labels(shell.sheet_host).has("Mills are expanding."), "news route lost campaign reports")
	shell.open_campaign_page("dispatches")
	_expect(_labels(shell.sheet_host).has("Mills are expanding."), "dispatch route lost campaign reports")
	shell.open_campaign_page("ledger")
	_expect(shell.sheet_host.find_children("*", "Button", true, false).back().text == "Switzerland · 3",
		"ledger route lost campaign rankings")
	shell.open_campaign_page("guide")
	_expect(_labels(shell.sheet_host).has("Start here"), "guide route did not open")
	shell._clear_campaign_page()
	shell.set_sheet_open(true)
	for index in PAGES.size():
		var page: VBoxContainer = PAGES[index].new()
		shell.sheet_host.add_child(page)
		if index == 0:
			page.show_coach("over", 2)
			_expect(_labels(page).has("Start here"), "early guide coach missing")
		elif index == 1:
			page.set_campaign_view(_fixture)
			_expect(_labels(page).has("Campaign reports are unavailable."), "fixture report gap missing")
			var sample := _fixture.duplicate()
			sample["reports"] = [{"month": 25, "category": "economy", "text": "Mills are expanding."}]
			sample["battles"] = []
			page.set_campaign_view(sample)
			_expect(_labels(page).has("Mills are expanding."), "supplied report not displayed")
			_expect(_labels(page).has("No battles yet."), "empty battles state missing")
		else:
			page.set_campaign_view(_fixture)
			_expect(_labels(page).has("Switzerland"), "fixture nation missing")
			_expect(_labels(page).has("Literacy · 74%"), "fixture literacy differs")
			_expect(_labels(page).has("World rankings are unavailable."), "fixture ranking gap missing")
			var sample := _fixture.duplicate()
			sample["ledger"] = [{"name": "Switzerland", "tag": "SWI", "rank": 3}]
			page.set_campaign_view(sample)
			_expect(page.find_children("*", "Button", true, false).back().text == "Switzerland · 3", "supplied rank differs")
		await process_frame
		await process_frame
		var context := "%s at %s, %s" % [TITLES[index], target, scale_factor]
		_expect(page.get_child(0).text == TITLES[index], context + " title translation")
		var sheet: Control = shell.get_node("Sheet")
		for control in page.find_children("*", "Control", true, false):
			if not control.is_visible_in_tree():
				continue
			var bounds: Rect2 = control.get_global_rect()
			_expect(bounds.position.x >= sheet.position.x and bounds.end.x <= target.x, context + " overruns width %s %s %s" % [control.name, bounds, sheet.get_rect()])
			if control is Button:
				_expect(bounds.size.x >= 44 and bounds.size.y >= 44, context + " touch target")
		shell.sheet_host.remove_child(page)
		page.queue_free()
	viewport.queue_free()


func _labels(parent: Control) -> Array[String]:
	var labels: Array[String] = []
	for label in parent.find_children("*", "Label", true, false):
		labels.append(label.text)
	return labels


func _buttons(parent: Control) -> Array[String]:
	var texts: Array[String] = []
	for button in parent.find_children("*", "Button", true, false):
		texts.append(button.text)
	return texts


func _expect(condition: bool, message: String) -> void:
	if not condition:
		_failures.append(message)
