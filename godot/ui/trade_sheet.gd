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
