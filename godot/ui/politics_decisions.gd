## The old Politics page's "Decisions" card and "Choose the government" buttons (src/ui3.js pgPol).
## Static builders only: the sheet passes its own frames in and sends the orders.
extends RefCounted

const UI := preload("res://ui/parchment.gd")


## `order` sends a command; `ask` opens the sheet's confirm dialog (title, body, confirm, action).
static func card(body: VBoxContainer, politics: Dictionary, order: Callable, ask: Callable, row: Callable, line: Callable) -> void:
	var decisions: Array = politics.get("decisions", [])
	if decisions.is_empty():
		body.add_child(UI.label("No decisions are open to us now.", 16, UI.MUTED, UI.ITALIC))
	for decision: Dictionary in decisions:
		var ready := str(decision["state"]) == "ok"
		var detail := str(decision["text"])
		if str(decision.get("why", "")) != "":
			detail += " " + str(decision["why"])
		var entry: HBoxContainer = row.call(body, str(decision["name"]), detail)
		entry.name = "Decision_%s" % decision["id"]
		var button := UI.pill("Enact", ready)
		button.name = "Take"
		button.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		if not ready:
			UI.disable(button)
		var warning := "%s\nA decision is taken once and cannot be undone." % decision["text"]
		var command := {"kind": "decision", "id": decision["id"]}
		button.pressed.connect(ask.bind(str(decision["name"]), warning, "Enact", order.bind(command)))
		entry.add_child(button)
		line.call(body)
	var taken: Array = politics.get("taken", [])
	if not taken.is_empty():
		var note := UI.label("Taken: %s." % "; ".join(PackedStringArray(taken)), 14, UI.MUTED, UI.ITALIC)
		note.name = "Taken"
		body.add_child(note)


static func open_count(politics: Dictionary) -> String:
	var open := 0
	for decision: Dictionary in politics.get("decisions", []):
		open += int(str(decision["state"]) == "ok")
	return "%d open" % open if open > 0 else ""


static func government(body: VBoxContainer, politics: Dictionary, current: String, elected: bool, order: Callable) -> void:
	var parties: Array = politics.get("parties", [])
	if parties.is_empty():
		return
	body.add_child(UI.smallcaps("Choose the government", 17))
	var why := "Under this constitution, the voters decide." if elected \
		else "The monarch appoints the government. Pick the party you want in power."
	body.add_child(UI.label(why, 14, UI.MUTED, UI.ITALIC))
	var flow := HFlowContainer.new()
	flow.name = "Parties"
	flow.add_theme_constant_override("h_separation", 6)
	flow.add_theme_constant_override("v_separation", 6)
	for party: Dictionary in parties:
		var button := UI.pill(str(party["name"]), str(party["id"]) == current, 14)
		button.name = "Party_%s" % party["id"]
		if elected:
			UI.disable(button)
		elif str(party["id"]) != current:
			button.pressed.connect(order.bind({"kind": "government", "party": party["id"]}))
		flow.add_child(button)
	body.add_child(flow)
