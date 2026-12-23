extends "res://ui/page_kit.gd"
## The Cabinet page, the old game's overview (src/ui.js pgOver): the pills to the national pages,
## this month's note, "Your century so far" and the state of the nation.

signal page_requested(page: String)

const NATION := preload("res://ui/nation_sheet.gd")
const ENGLISH := preload("res://ui/nation_sheet.en.translation")
const VIGNETTE := preload("res://art/ui/vignette_nat.svg")
const MONTHS := 12
## Pill: node name, string key, page it opens.
const ORDERS := [
	["Budget", "NATION_SECTION_BUDGET", "nat"], ["Army", "CAB_ARMY", "mil"], ["Research", "CAB_RESEARCH", "research"],
	["Works", "CAB_WORKS", "works"], ["Diplomacy", "CAB_DIPLOMACY", "dip"],
]

var _view: Dictionary = {}


func _ready() -> void:
	TranslationServer.add_translation(ENGLISH)
	_render()


func set_campaign_view(view: Dictionary) -> void:
	_view = view
	if is_node_ready():
		_render()


func _render() -> void:
	clear_page()
	var nation: Dictionary = _view.get("nation", {})
	if nation.is_empty():
		add_child(UI.label(tr("NATION_UNAVAILABLE"), 16, UI.MUTED, UI.ITALIC))
		return
	var orders := HFlowContainer.new()
	orders.name = "Orders"
	orders.add_theme_constant_override("h_separation", 6)
	for order: Array in ORDERS:
		var button := UI.pill(tr(order[1]))
		button.name = order[0]
		button.pressed.connect(page_requested.emit.bind(order[2]))
		orders.add_child(button)
	add_child(orders)
	_brief(nation)
	_chronicle()
	_state(nation)
	pass_touches(self)


func _brief(nation: Dictionary) -> void:
	var body := card("Brief", UI.PANEL2, false)
	var month := int(_view.get("month", 0))
	var date := "%s %d" % [tr("PLAY3_MONTH_%d" % (posmod(month, MONTHS) + 1)), 1836 + floori(month / float(MONTHS))]
	body.add_child(UI.label("%s · %s" % [_view.get("name", ""), date], 16, UI.INK, UI.BOLD))
	var research: Dictionary = _view.get("research", {})
	var stats: Dictionary = nation.get("stat", {})
	var treasury := float(_view.get("treasury", 0))
	var net := float(stats.get("net", 0))
	if not research.is_empty() and str(research.get("pick", "")) == "":
		_urgent(body, tr("CAB_NO_RESEARCH"), "research")
	elif net < 0 and treasury < -net * 6:
		_urgent(body, tr("CAB_MONEY_SHORT"), "nat")
	var line := UI.label(tr("CAB_TREASURY") % [money(treasury), ("+" if net >= 0 else "−") + money(absf(net))], 16)
	line.name = "Treasury"
	body.add_child(line)


func _urgent(body: VBoxContainer, text: String, page: String) -> void:
	var button := UI.pill(text, true)
	button.name = "Urgent"
	button.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	button.pressed.connect(page_requested.emit.bind(page))
	body.add_child(button)


func _chronicle() -> void:
	var body := frame(tr("CAB_CENTURY"))
	var reports: Array = _view.get("reports", [])
	var told := tr("CAB_HEADLINES") if not reports.is_empty() else tr("CAB_NO_HEADLINES")
	body.add_child(UI.label(told, 14, UI.MUTED))
	if not reports.is_empty():
		var latest := UI.label(str(reports[0].get("text", "")), 16, UI.INK, UI.ITALIC)
		latest.name = "Latest"
		body.add_child(latest)
	var read := UI.pill(tr("CAB_READ"))
	read.name = "ReadChronicle"
	read.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	read.pressed.connect(page_requested.emit.bind("news"))
	body.add_child(read)


func _state(nation: Dictionary) -> void:
	headpiece(VIGNETTE, tr("CAB_STATE_TITLE"), tr("CAB_SUMMARY_FOR") % _view.get("name", ""))
	var stats: Dictionary = nation.get("stat", {})
	var body := frame(tr("NATION_SECTION_STATE"))
	var tiles := grid(body)
	var rank := 0
	var ledger: Array = _view.get("ledger", [])
	for row: Dictionary in ledger:
		if str(row.get("tag", "")) == str(_view.get("country", "")):
			rank = int(row.get("rank", 0))
	tile(tiles, "Rank", tr("NATION_RANK"), NATION.ordinal(rank, self) if rank > 0 else "—", tr("CAB_OF") % ledger.size())
	tile(tiles, "People", tr("NATION_PEOPLE"), people(float(stats.get("pop", 0))),
		tr("NATION_LITERACY") + " " + percent(float(stats.get("lit", 0))))
	tile(tiles, "AnnualIncome", tr("NATION_ANNUAL_INCOME"), money(float(stats.get("gdp", 0)) * 12.0), tr("NATION_A_YEAR"))
	tile(tiles, "Prestige", tr("NATION_PRESTIGE"), str(floori(float(nation.get("pres", 0)) + 0.5)), "")
	var wars: Array = []
	for tag in nation.get("war", []):
		for row: Dictionary in ledger:
			if str(row.get("tag", "")) == str(tag):
				wars.append(str(row.get("name", tag)))
	fact(body, "Wars", tr("CAB_WARS"), ", ".join(wars) if not wars.is_empty() else tr("CAB_PEACE"),
		UI.RED if not wars.is_empty() else UI.TURQ)
	var budget := frame(tr("CAB_MONTH_BUDGET"))
	var income := float(stats.get("taxes", 0)) + float(stats.get("tariffs", 0))
	var spent := float(stats.get("pay", 0)) + float(stats.get("gov", 0)) + float(stats.get("interest", 0))
	var top := maxf(1.0, maxf(income, spent))
	gauge(budget, "Income", tr("CAB_INCOME"), income / top, money(income), UI.TURQ)
	gauge(budget, "Spent", tr("CAB_SPENT"), spent / top, money(spent), UI.RED)
	var open := UI.pill(tr("CAB_OPEN_BUDGET"))
	open.name = "OpenBudget"
	open.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	open.pressed.connect(page_requested.emit.bind("nat"))
	budget.add_child(open)
