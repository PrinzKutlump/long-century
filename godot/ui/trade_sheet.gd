extends VBoxContainer

# The shell owns scrolling. A CampaignView is replaced after each published turn.
func set_campaign_view(view: Dictionary) -> void:
	for child in get_children():
		remove_child(child)
		child.queue_free()
	var nation: Dictionary = view.get("nation", {})
	var stats: Dictionary = nation.get("stat", {})
	_add_text(tr("TRADE_TITLE"))
	_add_text(tr("TRADE_IMPORTS") % _money(float(stats.get("imp", 0))))
	_add_text(tr("TRADE_EXPORTS") % _money(float(stats.get("exp", 0))))
	var prices: Dictionary = view.get("world", {}).get("price", {})
	if not prices.is_empty():
		_add_flow(tr("TRADE_BOUGHT"), nation.get("_tIm", {}), prices, tr("TRADE_FROM_SPHERE"))
		_add_flow(tr("TRADE_SOLD"), nation.get("_tEx", {}), prices, tr("TRADE_TO_SPHERE"))


func _add_flow(title: String, amounts: Dictionary, prices: Dictionary, sphere_label: String) -> void:
	_add_text(title)
	var rows: Array[Dictionary] = []
	for good: String in amounts:
		var price := float(prices[good])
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
