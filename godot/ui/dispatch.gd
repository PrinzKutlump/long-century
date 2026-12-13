extends VBoxContainer
## A dispatch inbox for the shell's scrolling sheet host.
## Reads the campaign's dispatch records or the exported historical dispatch list.

signal decision_requested

const CARD = preload("res://ui/event_card.gd")


func set_campaign_view(view: Dictionary) -> void:
	var records: Array = []
	for report: Dictionary in view.get("reports", []):
		records.append({"t": report["month"], "x": report["text"]})
	var decision: Variant = view.get("decision")
	show_dispatches(records, decision if decision is Dictionary else {})


func show_dispatches(records: Array, decision: Dictionary = {}) -> void:
	for child in get_children():
		remove_child(child)
		child.queue_free()
	add_theme_constant_override("separation", 12)
	CARD.add_paragraph(self, "Dispatches", "Heading", true)
	if not decision.is_empty():
		var open_card := Button.new()
		open_card.text = "Open the decree"
		open_card.custom_minimum_size.y = 44
		open_card.pressed.connect(func(): decision_requested.emit())
		CARD.add_paragraph(self, decision["title"], "PendingDecision")
		add_child(open_card)
	if records.is_empty() and decision.is_empty():
		CARD.add_paragraph(self, "No letters yet.", "EmptyInbox")
	for record: Dictionary in records:
		_add_dispatch(record)


func _add_dispatch(record: Dictionary) -> void:
	var entry := VBoxContainer.new()
	entry.set_meta("dispatch_id", record.get("id"))
	entry.add_theme_constant_override("separation", 4)
	add_child(entry)
	CARD.add_paragraph(entry, record.get("title", record.get("ti", "")), "Title", true)
	var month: Variant = record.get("t", record.get("date"))
	if month != null:
		CARD.add_paragraph(entry, CARD.campaign_date(int(month)), "Date")
	CARD.add_paragraph(entry, record.get("x", ""), "Body")
	if record.has("o"):
		CARD.add_paragraph(entry, "You chose: %s" % record["o"], "Choice")
	CARD.add_paragraph(entry, record.get("ot", ""), "ChoiceDetails")
	CARD.add_paragraph(entry, record.get("history", ""), "HistoricalRecord")
