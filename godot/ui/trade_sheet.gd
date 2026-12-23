extends "res://ui/menu_page.gd"
## B606: the Trade and World market frames of the old Economy page (src/ui3.js pgEco), with the
## headpiece. Every flow is valued at the live world price in world.price (GD20c).

const VIGNETTE = preload("res://art/ui/vignette_economy_trade.svg")


func _build() -> void:
	headpiece(VIGNETTE, tr("TRADE_TITLE"), "Goods bought and sold, and the prices of the world")
	var nation: Dictionary = _view.get("nation", {})
	var stats: Dictionary = nation.get("stat", {})
	var trade: Dictionary = _menus().get("trade", {})
	var prices: Dictionary = {}
	var raw_prices: Variant = (_view.get("world", {}) as Dictionary).get("price", {})
	if raw_prices is Dictionary:
		prices = raw_prices
	jumpbar(["Trade", "Market"])
	var lead := str(trade.get("leader", ""))
	var followers := int(trade.get("followers", 0))
	var sphere := "Spheres of the Great Powers trade among themselves without tariffs."
	if lead != "":
		sphere = "We are in the sphere of %s: its goods reach us first and pay no tariff." % lead
	elif followers > 0:
		sphere = "We lead a sphere of %d states: goods pass between us without tariffs." % followers
	var body := frame(tr("TRADE_TITLE"), "", "A month's flow, by value. " + sphere)
	tiles(body, [["Imports", money(float(stats.get("imp", 0))), "a month"],
		["Exports", money(float(stats.get("exp", 0))), "a month"]])
	sub_head(body, tr("TRADE_BOUGHT"))
	var bought: Variant = nation.get("_tIm")
	if bought is Dictionary:
		_flow(body, bought, prices, tr("TRADE_FROM_SPHERE"), UI.RED)
	else:
		note(body, tr("TRADE_PENDING"))
	sub_head(body, tr("TRADE_SOLD"))
	var sold: Variant = nation.get("_tEx")
	if sold is Dictionary:
		_flow(body, sold, prices, tr("TRADE_TO_SPHERE"), UI.TURQ)
	_market(frame("World market", "", "Prices against their 1836 level."), trade.get("market", []))


func _flow(body: VBoxContainer, amounts: Dictionary, prices: Dictionary, sphere_label: String, color: Color) -> void:
	var rows: Array[Dictionary] = []
	for good: String in amounts:
		var price := float(prices.get(good, 0.0))
		rows.append({"good": good, "value": amounts[good][0] * price, "sphere": amounts[good][1] * price, "index": rows.size()})
	rows.sort_custom(func(a: Dictionary, b: Dictionary) -> bool:
		return a.index < b.index if a.value == b.value else a.value > b.value)
	if rows.is_empty():
		note(body, tr("TRADE_NO_FLOW"))
		return
	var most := maxf(1.0, float(rows[0].value))
	for entry: Dictionary in rows.slice(0, 7):
		row(body, tr("GD20B_GOOD_" + str(entry.good).to_upper()), {
			"sub": sphere_label if entry.sphere > entry.value * 0.05 else "",
			"bar": float(entry.value) / most, "bar_color": color, "value": money(entry.value)})


func _market(body: VBoxContainer, market: Array) -> void:
	for good: Dictionary in market:
		var price := float(good.get("price", 0.0))
		var ratio := price / maxf(float(good.get("base", 1.0)), 0.001)
		var marks := PackedStringArray()
		if float(good.get("imported", 0.0)) > 0.05:
			marks.append("import %d%%" % floori(float(good["imported"]) * 100 + 0.5))
		if good.get("short", false):
			marks.append("short")
		var change := floori((ratio - 1.0) * 100 + 0.5)
		row(body, str(good["n"]), {"sub": " · ".join(marks), "value": "£%.2f" % price,
			"value_sub": "%s%d%% on 1836" % ["+" if change >= 0 else "", change],
			"value_color": UI.RED if ratio > 1.15 else (UI.TURQ if ratio < 0.85 else UI.INK)})
