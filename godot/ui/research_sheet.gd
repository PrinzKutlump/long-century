extends "res://ui/menu_page.gd"
## B609: the Research page as the old JS game drew it (src/ui4.js pgTech): the scholars with their
## progress and queue, factory adoption, then one folding frame for each field.
## GD20c (#1174): configure(preview, command) as build_mode.gd; preview gives live study costs.

const VIGNETTE = preload("res://art/ui/vignette_research.svg")
const QUEUE_CAPACITY := 5
const FIELDS := ["army", "navy", "com", "cul", "ind"]
const UNIT_KEYS := {
	"eng": "RESEARCH_UNIT_ENG", "mg": "RESEARCH_UNIT_MG", "tank": "RESEARCH_UNIT_TANK",
	"steam": "RESEARCH_UNIT_STEAM", "iron": "RESEARCH_UNIT_IRON", "cru": "RESEARCH_UNIT_CRU",
	"bb": "RESEARCH_UNIT_BB", "air": "RESEARCH_UNIT_AIR",
}
const STRINGS = preload("res://ui/strings.en.translation")

var _preview: Callable


func _init() -> void:
	super()
	page = "research"
	TranslationServer.add_translation(STRINGS)


func configure(preview: Callable, command: Callable) -> void:
	_preview = preview
	exec_command = command
	if not _view.is_empty():
		redraw()


func _draw_page() -> void:
	headpiece(VIGNETTE, tr("RESEARCH_TITLE"), tr("MN_RES_LINE"))
	var research: Dictionary = _view.get("research", {})
	var techs: Array = research.get("techs", [])
	var nation: Dictionary = _view.get("nation", {})
	if techs.is_empty() or nation.is_empty():
		note(self, tr("MN_RES_NONE"))
		return
	var pills: Array = [tr("MN_NOW"), tr("MN_ADOPTION")]
	for field: String in FIELDS:
		pills.append(tr("RESEARCH_" + field.to_upper()))
	jump_pills(pills)
	add_result_line()
	var studies := {}
	for tech: Dictionary in techs:
		studies[tech.id] = tech
	_scholars(frame(tr("MN_SCHOLARS"), "", tr("MN_SCHOLARS_INFO")), nation, studies, research.get("pick"))
	_adoption(frame(tr("MN_ADOPTION_TITLE")))
	var year := 1836 + floori(float(_view.get("month", 0)) / 12.0)
	for field: String in FIELDS:
		var rows: Array = techs.filter(func(tech): return tech.field == field)
		var known := rows.filter(func(tech): return bool(tech.get("known", false))).size()
		var open := rows.any(func(tech): return bool(tech.get("available", false)) and not bool(tech.get("known", false)))
		var body := frame(tr("RESEARCH_" + field.to_upper()), tr("MN_OF") % [known, rows.size()], "",
			field != FIELDS[0] and not open)
		for tech: Dictionary in rows:
			_study(body, tech, nation, research.get("pick"), year)


func _scholars(body: VBoxContainer, nation: Dictionary, studies: Dictionary, pick: Variant) -> void:
	var stats: Dictionary = nation.get("stat", {})
	var points := float(stats.get("rp", 0))
	var banked := float(nation.get("rp", 0))
	var tiles := grid(body, 3)
	tile(tiles, tr("MN_POINTS"), "%.1f" % points, tr("MN_A_MONTH")).name = "Points"
	tile(tiles, tr("MN_BANKED"), str(floori(banked)), tr("MN_IN_HAND")).name = "Banked"
	tile(tiles, tr("MN_KNOWN"), str((nation.get("tech", {}) as Dictionary).size()),
		tr("MN_OF_STUDIES") % studies.size()).name = "Known"
	var current: Variant = nation.get("res")
	if current != null and studies.has(current):
		var active: Dictionary = studies[current]
		var cost := _cost(active)
		text_line(body, str(active.name), 19, UI.INK, UI.BOLD).name = "Current"
		note(body, _fx_text(active))
		gauge(body, tr("MN_PROGRESS"), banked / maxf(1.0, cost), tr("MN_OF") % [floori(banked), cost], UI.TURQ)
		if points > 0:
			note(body, _estimate(ceili(maxf(0, cost - banked) / points)))
	else:
		note(body, tr("MN_SCHOLARS_IDLE"))
		if pick != null and studies.has(pick) and not bool(studies[pick].get("known", false)):
			var start := pill(tr("RESEARCH_START_PICK") % studies[pick].name, true,
				order.bind({"kind": "research", "tech": pick}), _refusal())
			start.name = "StartPick"
			body.add_child(start)
	_queue(body, nation.get("resQ", []), studies)


func _queue(body: VBoxContainer, queue: Array, studies: Dictionary) -> void:
	note(body, tr("MN_QUEUE_NOTE") % [queue.size(), QUEUE_CAPACITY])
	for index in queue.size():
		var id: String = queue[index]
		var queued: Dictionary = studies[id]
		var row := item(body, "%d. %s" % [index + 1, queued.name],
			"%s · %s" % [_fx_text(queued), tr("RESEARCH_COST") % _cost(queued)])
		row.name = "Queued_" + id
		var up := pill("↑", false, order.bind({"kind": "researchQueue", "op": "move", "tech": id, "direction": -1}),
			tr("RESEARCH_FIRST") if index == 0 else _refusal())
		up.name = "Up"
		var down := pill("↓", false, order.bind({"kind": "researchQueue", "op": "move", "tech": id, "direction": 1}),
			tr("RESEARCH_LAST") if index == queue.size() - 1 else _refusal())
		down.name = "Down"
		var remove := pill(tr("RESEARCH_REMOVE"), false,
			order.bind({"kind": "researchQueue", "op": "remove", "tech": id}), _refusal())
		remove.name = "Remove"
		for button: Button in [up, down, remove]:
			row.add_child(button)
		line(body)


func _adoption(body: VBoxContainer) -> void:
	var rows: Array = _data.get("adoption", [])
	for row: Dictionary in rows:
		var needs := PackedStringArray()
		var cost: Dictionary = row["cost"]
		for good: String in cost:
			needs.append("%d %s" % [roundi(cost[good]), good])
		var title := tr("MN_WORKS_IN") % [row["n"], row["pn"]]
		var detail := "%s · %s · %s" % [row["method"], ", ".join(needs), tr("MN_GAIN") % percent(row["gain"])]
		var entry := item(body, title, detail)
		var command := {"kind": "upgrade", "province": row["p"], "factory": row["i"]}
		var review := pill(tr("MN_REVIEW_ADOPTION"), false, ask.bind(title,
			tr("MN_MODERNIZE_BODY") % [row["pn"], ", ".join(needs)], tr("MN_MODERNIZE"), order.bind(command)), _refusal())
		review.name = "Adopt"
		entry.add_child(review)
		line(body)
	if rows.is_empty():
		note(body, tr("MN_NO_ADOPTION"))


func _study(body: VBoxContainer, tech: Dictionary, nation: Dictionary, pick: Variant, year: int) -> void:
	var known := bool(tech.get("known", false))
	var current: bool = tech.id == nation.get("res")
	var open := bool(tech.get("available", false)) and not known and not current
	var value := ""
	var unit := ""
	if known:
		value = tr("RESEARCH_COMPLETE")
	elif current:
		value = tr("RESEARCH_IN_PROGRESS")
	elif open:
		value = str(_cost(tech))
		unit = tr("MN_POINTS_UNIT")
	else:
		value = tr("RESEARCH_LATER") % maxi(year, int(tech.year) - 4)
	var title := str(tech.name)
	if tech.id == pick:
		title += " · " + tr("RESEARCH_MINISTER_PICK")
	var row := item(body, title, "%s · %d" % [_fx_text(tech), int(tech.year)], value, unit, -1.0, UI.GOLD, _tick(known))
	row.name = "Study_" + str(tech.id)
	if open:
		var study := pill(tr("RESEARCH_START"), tech.id == pick,
			order.bind({"kind": "research", "tech": tech.id}), _refusal())
		study.name = "Study"
		row.add_child(study)
		var queue: Array = nation.get("resQ", [])
		var why := _refusal()
		if tech.id in queue:
			why = tr("RESEARCH_QUEUED")
		elif queue.size() >= QUEUE_CAPACITY:
			why = tr("RESEARCH_QUEUE_FULL")
		var label := tr("MN_QUEUED_SHORT") if tech.id in queue else tr("RESEARCH_ENQUEUE")
		var enqueue := pill(label, false, order.bind({"kind": "researchQueue", "op": "add", "tech": tech.id}), why)
		enqueue.name = "Enqueue"
		row.add_child(enqueue)
	line(body)


## The round check mark of a study row (.ck).
func _tick(known: bool) -> Control:
	var node := Control.new()
	node.custom_minimum_size = Vector2(26, 26)
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	node.draw.connect(func() -> void:
		var centre := Vector2(13, 13)
		if known:
			node.draw_circle(centre, 12, UI.TURQ)
			node.draw_polyline([Vector2(7, 13), Vector2(11, 18), Vector2(19, 8)], UI.CREAM, 2.5, true)
		else:
			node.draw_arc(centre, 11.5, 0, TAU, 32, UI.LINE2, 1.5, true))
	return node


func _refusal() -> String:
	return "" if exec_command.is_valid() else tr("RESEARCH_ORDERS_UNAVAILABLE")


func _estimate(months: int) -> String:
	if months == 0:
		return tr("RESEARCH_DONE_NEXT")
	if months == 1:
		return tr("RESEARCH_MONTH_LEFT")
	return tr("RESEARCH_MONTHS_LEFT") % months


## techFxTxt(t) from src/ui4.js: the effect preview printed on every study row.
func _fx_text(tech: Dictionary) -> String:
	var parts := PackedStringArray()
	for key: String in tech.get("fx", {}):
		var value: Variant = tech.fx[key]
		if key == "unit":
			var unit_key := str(UNIT_KEYS.get(str(value), ""))
			var unit_name := tr(unit_key) if not unit_key.is_empty() else str(value)
			parts.append(tr("RESEARCH_FX_UNIT") % unit_name)
		elif key == "good":
			parts.append(tr("RESEARCH_FX_GOOD") % tr("GD20B_GOOD_" + str(value).to_upper()))
		elif key == "rail":
			parts.append(tr("RESEARCH_FX_RAIL") % int(value))
		else:
			var amount := float(value)
			var shown := str(amount * 100.0) if absf(amount) < 0.01 else str(roundi(amount * 100.0))
			parts.append("%s %s%s%%" % [_fx_label(key), "+" if amount > 0 else "", shown])
	return ", ".join(parts)


## The JS screen prints the raw effect key; the string table covers the known ones.
func _fx_label(key: String) -> String:
	var id := "RESEARCH_FX_" + key.to_upper()
	var text := tr(id)
	return key if text == id else text


## The live study cost, or the view's own techCost when the campaign supplies no preview.
func _cost(tech: Dictionary) -> int:
	if _preview.is_valid():
		var preview: Variant = _preview.call(str(tech.get("id", "")))
		if preview is Dictionary and bool((preview as Dictionary).get("ok", false)):
			return int((preview as Dictionary).get("cost", 0))
	return int(tech.get("cost", 0))
