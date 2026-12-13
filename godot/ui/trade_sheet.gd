extends VBoxContainer

# The shell owns scrolling. A CampaignView is replaced after each published turn.
# GD20c (#1174): every flow is valued at the live world price in world.price, and the
# headings follow the JS Trade tab even when a month has no figures yet.

func set_campaign_view(view: Dictionary) -> void:
	for child in get_children():
		remove_child(child)
		child.queue_free()
	var nation: Dictionary = view.get("nation", {})
	var stats: Dictionary = nation.get("stat", {})
	var prices: Dictionary = {}
	var raw_prices: Variant = (view.get("world", {}) as Dictionary).get("price", {})
	if raw_prices is Dictionary:
		prices = raw_prices
	_add_text(tr("TRADE_TITLE"))
	_add_text(tr("TRADE_IMPORTS") % _money(float(stats.get("imp", 0))))
	_add_text(tr("TRADE_EXPORTS") % _money(float(stats.get("exp", 0))))
	_add_text(tr("TRADE_BOUGHT"))
	var bought: Variant = nation.get("_tIm")
	if bought is Dictionary:
		_add_flow(bought, prices, tr("TRADE_FROM_SPHERE"))
	else:
		_add_text(tr("TRADE_PENDING"))
	_add_text(tr("TRADE_SOLD"))
	var sold: Variant = nation.get("_tEx")
	if sold is Dictionary:
		_add_flow(sold, prices, tr("TRADE_TO_SPHERE"))


func _add_flow(amounts: Dictionary, prices: Dictionary, sphere_label: String) -> void:
	var rows: Array[Dictionary] = []
	for good: String in amounts:
		var price := float(prices.get(good, 0.0))
		rows.append({"good": good, "value": amounts[good][0] * price, "sphere": amounts[good][1] * price, "index": rows.size()})
	rows.sort_custom(func(a: Dictionary, b: Dictionary) -> bool:
		return a.index < b.index if a.value == b.value else a.value > b.value)
	if rows.is_empty():
		_add_text(tr("TRADE_NO_FLOW"))
		return
	for row in rows.slice(0, 7):
		var label := tr("TRADE_ROW") % [tr("GD20B_GOOD_" + row.good.to_upper()), _money(row.value)]
		if row.sphere > row.value * 0.05:
			label += "\n" + sphere_label
		_add_text(label)


func _add_text(value: String) -> void:
	var label := Label.new()
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.text = value
	add_child(label)


func _money(value: float) -> String:
	var amount := absf(value)
	var sign_text := "−" if value < 0 else ""
	if amount >= 10_000_000:
		return "£%s%.0fM" % [sign_text, amount / 1_000_000]
	if amount >= 1_000_000:
		return "£%s%.1fM" % [sign_text, amount / 1_000_000]
	if amount >= 10_000:
		return "£%s%dk" % [sign_text, floori(amount / 1_000 + 0.5)]
	if amount >= 1_000:
		return "£%s%.1fk" % [sign_text, amount / 1_000]
	return "£%s%d" % [sign_text, floori(amount + 0.5)]
