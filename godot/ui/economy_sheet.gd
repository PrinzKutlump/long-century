extends "res://ui/menu_page.gd"
## B609: the Economy page as the old JS game drew it (src/ui3.js pgEco): headpiece, jump pills and
## the Summary, Building, Industry, Prices, Trade and World market frames.

signal page_requested(page: String)

const VIGNETTE = preload("res://art/ui/vignette_economy.svg")
const POLICIES := ["balanced", "industry", "essentials"]
const LINES := [Color("#9C2A22"), Color("#126E63"), Color("#8A6116"), Color("#3F6F8F"), Color("#8A5AA8"), Color("#5A4636")]

## The goods drawn on the price chart (at most six, as before).
static var _chosen: Array = []
static var _markets_open := false


func _init() -> void:
	super()
	page = "eco"


func _draw_page() -> void:
	headpiece(VIGNETTE, tr("MN_ECO_TITLE"), tr("MN_ECO_LINE"))
	if _data.is_empty():
		note(self, tr("MN_ECO_NONE"))
		return
	jump_pills([tr("MN_SUMMARY"), tr("MN_BUILDING"), tr("MN_INDUSTRY"), tr("MN_PRICES"), tr("MN_TRADE"), tr("MN_MARKET")])
	add_result_line()
	_summary(frame(tr("MN_SUMMARY")))
	var projects: Array = _data["projects"]
	_building(frame(tr("MN_BUILDING"), tr("MN_UNDER_WAY_N") % projects.size() if projects else tr("MN_IDLE")), projects)
	_industry(frame(tr("MN_INDUSTRY"), "", tr("MN_INDUSTRY_INFO")))
	_prices(frame(tr("MN_PRICES_TITLE"), "", "", true))
	_trade(frame(tr("MN_TRADE"), "", tr("MN_TRADE_INFO") + " " + str(_data["sphere"])))
	_market(frame(tr("MN_MARKET_TITLE"), "", "", true))


func _summary(body: VBoxContainer) -> void:
	var tiles := grid(body, 2)
	tile(tiles, tr("MN_NATIONAL_INCOME"), money(_data["income"]), tr("MN_A_YEAR"), _data["incomeHistory"]).name = "NationalIncome"
	tile(tiles, tr("MN_CAPITAL"), money(_data["invest"]), tr("MN_PRIVATE")).name = "CapitalToInvest"
	tile(tiles, tr("MN_IMPORTS"), money(_data["imports"]), tr("MN_A_MONTH")).name = "Imports"
	tile(tiles, tr("MN_EXPORTS"), money(_data["exports"]), tr("MN_A_MONTH")).name = "Exports"
	var life := float(_data["life"])
	gauge(body, tr("MN_LIFE_NEEDS"), life, percent(life), UI.RED if life < 0.6 else UI.TURQ, 0.6)
	gauge(body, tr("MN_EVERYDAY_NEEDS"), _data["everyday"], percent(_data["everyday"]), UI.TURQ)
	pair(body, tr("MN_WORKERS"), people(_data["workers"])).name = "FactoryWorkers"
	pair(body, tr("MN_IMMIGRANTS"), people(_data["immigrants"])).name = "Immigrants"
	_markets(body)

	body.add_child(UI.smallcaps(tr("MN_IMPORT_POLICY"), 18))
	note(body, tr("MN_POLICY_NOTE"))
	var choices := HBoxContainer.new()
	choices.add_theme_constant_override("separation", 6)
	body.add_child(choices)
	for policy: String in POLICIES:
		var current: bool = _data["policy"] == policy
		var button := pill(tr("MN_POLICY_" + policy.to_upper()), current,
			Callable() if current else order.bind({"kind": "importPolicy", "policy": policy}))
		button.name = "Policy_" + policy
		choices.add_child(button)
	pair(body, tr("MN_INTEREST"), money(_data["interest"])).name = "Interest"
	pair(body, tr("MN_DEBT_CHANGE"), money(_data["debtChange"])).name = "DebtChange"
	pair(body, tr("MN_DEBT"), money(_data["debt"])).name = "Debt"
	if float(_data["debt"]) > 0.0:
		var repay := pill(tr("MN_REPAY"), true, order.bind({"kind": "repayall"}))
		repay.name = "RepayAll"
		body.add_child(repay)
	pair(body, tr("MN_DIVIDENDS_IN"), money(_data["dividendsIn"])).name = "DividendsIn"
	pair(body, tr("MN_DIVIDENDS_OUT"), money(_data["dividendsOut"])).name = "DividendsOut"


func _markets(body: VBoxContainer) -> void:
	var toggle := pill(tr("MN_HOUSEHOLDS") + ("  ⌄" if _markets_open else "  ›"), false, func() -> void:
		_markets_open = not _markets_open
		redraw())
	toggle.name = "Households"
	body.add_child(toggle)
	if not _markets_open:
		return
	for house: Dictionary in _data["households"]:
		body.add_child(UI.smallcaps(str(house["n"]), 18))
		pair(body, tr("MN_SUBSISTENCE"), people(house["subsistence"]))
		pair(body, tr("MN_CRAFT"), people(house["craft"]))
		pair(body, tr("MN_CLERKS"), people(house["clerks"]))
		pair(body, tr("MN_CRAFT_OPEN"), people(house["craftVacancies"]))
		pair(body, tr("MN_CLERK_OPEN"), people(house["clerkVacancies"]))
		pair(body, tr("MN_HOUSE_INCOME"), money(house["income"]))
		pair(body, tr("MN_HOUSE_TAX"), money(house["tax"]))


func _building(body: VBoxContainer, projects: Array) -> void:
	for project: Dictionary in projects:
		item(body, str(project["nm"]), tr("MN_IN") % project["pn"], percent(project["pr"]), "", project["pr"])
		line(body)
	if projects.is_empty():
		note(body, tr("MN_NOTHING_BUILT"))
	var slots := float(_data["slots"])
	gauge(body, tr("MN_WORKS_UNDER_WAY"), projects.size() / maxf(1.0, slots),
		tr("MN_OF") % [projects.size(), int(slots)], UI.GOLD)
	var open := pill(tr("MN_OPEN_WORKS"), true, func() -> void: page_requested.emit("works"))
	open.name = "OpenWorks"
	body.add_child(open)


func _industry(body: VBoxContainer) -> void:
	var factories: Array = _data["factories"]
	var most := 1.0
	for row: Dictionary in factories:
		most = maxf(most, float(row["lv"]))
	for row: Dictionary in factories:
		var margin := float(row["margin"])
		var entry := item(body, str(row["n"]), tr("MN_LEVELS") % _trim(row["lv"]), percent(margin), tr("MN_MARGIN"),
			float(row["lv"]) / most)
		entry.name = "Factory"
		line(body)
	if factories.is_empty():
		note(body, tr("MN_NO_FACTORIES"))


func _trim(value: float) -> String:
	return str(roundi(value)) if is_equal_approx(value, roundf(value)) else "%.2f" % value


func _prices(body: VBoxContainer) -> void:
	var history: Dictionary = _data["priceHistory"]
	var market: Array = _data["market"]
	if _chosen.is_empty():
		for row: Dictionary in market.slice(0, 4):
			_chosen.append(row["g"])
	note(body, tr("MN_PRICE_NOTE"))
	var series: Array = []
	for index in _chosen.size():
		var values: Array = history.get(_chosen[index], [])
		if values.size() >= 2:
			series.append([values, LINES[index % LINES.size()]])
	if series.is_empty():
		note(body, tr("MN_PRICE_WAIT"))
	else:
		body.add_child(_chart(series))
	var chips := HFlowContainer.new()
	chips.add_theme_constant_override("h_separation", 6)
	chips.add_theme_constant_override("v_separation", 6)
	body.add_child(chips)
	for row: Dictionary in market:
		var good: String = row["g"]
		var button := pill(str(row["n"]), good in _chosen, _toggle_good.bind(good))
		button.name = "Good_" + good
		if good in _chosen:
			var colour: Color = LINES[_chosen.find(good) % LINES.size()]
			UI.style_button(button, UI.padded(UI.box(colour, Color.TRANSPARENT, 999), 15, 6), UI.CREAM)
		chips.add_child(button)


func _toggle_good(good: String) -> void:
	if good in _chosen:
		_chosen.erase(good)
	else:
		_chosen.append(good)
		if _chosen.size() > 6:
			_chosen.pop_front()
	redraw()


func _chart(series: Array) -> Control:
	var chart := Control.new()
	chart.name = "PriceChart"
	chart.custom_minimum_size.y = 170
	chart.mouse_filter = Control.MOUSE_FILTER_IGNORE
	chart.draw.connect(func() -> void:
		var low := 1.0
		var high := 1.0
		var count := 2
		for entry: Array in series:
			count = maxi(count, entry[0].size())
			for value: Variant in entry[0]:
				if value != null:
					low = minf(low, float(value))
					high = maxf(high, float(value))
		var span := maxf(0.2, high - low)
		var at_y := func(value: float) -> float: return chart.size.y - 12 - (value - low) / span * (chart.size.y - 24)
		var base: float = at_y.call(1.0)
		for x in range(36, int(chart.size.x), 14):
			chart.draw_line(Vector2(x, base), Vector2(x + 7, base), UI.LINE2, 1.0)
		for mark: float in [low, high]:
			chart.draw_string(UI.REGULAR, Vector2(0, at_y.call(mark) + 4), "%.1f" % mark,
				HORIZONTAL_ALIGNMENT_LEFT, -1, 13, UI.MUTED)
		for entry: Array in series:
			var points := PackedVector2Array()
			for index in entry[0].size():
				if entry[0][index] != null:
					points.append(Vector2(36 + index * (chart.size.x - 40) / (count - 1), at_y.call(float(entry[0][index]))))
			if points.size() >= 2:
				chart.draw_polyline(points, entry[1], 2.0, true))
	return chart


func _trade(body: VBoxContainer) -> void:
	var tiles := grid(body, 2)
	tile(tiles, tr("MN_IMPORTS"), money(_data["imports"]), tr("MN_A_MONTH"))
	tile(tiles, tr("MN_EXPORTS"), money(_data["exports"]), tr("MN_A_MONTH"))
	body.add_child(UI.smallcaps(tr("MN_BOUGHT"), 18))
	_flows(body, _data["bought"], tr("MN_FROM_SPHERE"), UI.RED)
	body.add_child(UI.smallcaps(tr("MN_SOLD"), 18))
	_flows(body, _data["sold"], tr("MN_TO_SPHERE"), UI.TURQ)


func _flows(body: VBoxContainer, rows: Array, sphere: String, fill: Color) -> void:
	if rows.is_empty():
		note(body, tr("MN_NONE") if _data["traded"] else tr("MN_TRADE_WAIT"))
		return
	var most := 1.0
	for row: Dictionary in rows:
		most = maxf(most, float(row["value"]))
	for row: Dictionary in rows:
		item(body, str(row["n"]), sphere if row["sphere"] else "", money(row["value"]), "", float(row["value"]) / most, fill)
		line(body)


func _market(body: VBoxContainer) -> void:
	note(body, tr("MN_MARKET_NOTE"))
	for row: Dictionary in _data["market"]:
		var notes := PackedStringArray()
		if float(row["imported"]) > 0.05:
			notes.append(tr("MN_IMPORT_SHARE") % percent(row["imported"]))
		if row["short"]:
			notes.append(tr("MN_SHORT"))
		var against := float(row["against"])
		var shift := roundi((against - 1.0) * 100.0)
		item(body, str(row["n"]), " · ".join(notes), "£%.2f" % row["price"],
			tr("MN_ON_1836") % ("%s%d%%" % ["+" if shift >= 0 else "", shift])).name = "Good"
		line(body)
