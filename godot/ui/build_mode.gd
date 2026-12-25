extends VBoxContainer
## Build selection and review. The campaign supplies the preview and command issuer.
## The issuer assigns current command serials, calls ExecCommand, and returns the queue id
## for accepted queue orders. Each preview row contains its command and estimated materials.
## GD22b (#1173): set_campaign_view makes the preview read the live construction, province
## rail and world price data; the host still supplies the ExecCommand adapter.

signal selection_changed(provinces: Array[String])
signal works_requested

const RAIL_COST := {"timber": 2400, "cement": 300, "steel": 250}
const RAIL_TECHS := {"rail1": 1, "rail2": 2, "rail3": 3, "electrify": 4, "synth": 5}
const HOLD_REFUSAL := "Only in provinces we hold."
const NO_RAIL_REFUSAL := "We need railway technology."
const BLD := {
	"fort": {"max": 5, "cost": {"cement":400,"steel":60,"timber":400}, "tech": "", "need": "", "scale": false, "level": "fort"}, "port": {"max": 3, "cost": {"timber":900,"cement":200,"machinery":30}, "tech": "", "need": "sea", "scale": false, "level": "port"},
	"uni": {"max": 2, "cost": {"cement":200,"paper":250,"furniture":150}, "tech": "", "need": "", "scale": false, "level": "uni"}, "hosp": {"max": 2, "cost": {"cement":150,"clothes":150,"furniture":100}, "tech": "", "need": "", "scale": false, "level": "hosp"},
	"irr": {"max": 3, "cost": {"timber":600,"cement":250,"machinery":20}, "tech": "", "need": "farm", "scale": false, "level": "irr"}, "minew": {"max": 3, "cost": {"timber":500,"steel":80,"machinery":40}, "tech": "", "need": "mine", "scale": false, "level": "minew"},
	"depot": {"max": 3, "cost": {"timber":500,"cement":200,"steel":80}, "tech": "rail1", "need": "rail", "scale": true, "level": ""}, "barracks": {"max": 3, "cost": {"timber":450,"cement":150,"clothes":80}, "tech": "", "need": "", "scale": true, "level": ""},
	"arsenal": {"max": 2, "cost": {"timber":400,"cement":350,"steel":150,"machinery":60}, "tech": "percussion", "need": "", "scale": true, "level": ""}, "dock": {"max": 2, "cost": {"timber":700,"cement":500,"steel":200,"machinery":60}, "tech": "ironclad", "need": "sea", "scale": true, "level": ""},
	"coal": {"max": 2, "cost": {"timber":300,"cement":120,"steel":60}, "tech": "ironclad", "need": "sea", "scale": true, "level": ""}, "telegraph": {"max": 2, "cost": {"timber":100,"machinery":25,"paper":60}, "tech": "telegraph", "need": "", "scale": true, "level": ""},
	"customs": {"max": 2, "cost": {"timber":250,"cement":150,"paper":100}, "tech": "", "need": "sea", "scale": true, "level": ""}, "bank": {"max": 2, "cost": {"cement":250,"furniture":150,"paper":150}, "tech": "", "need": "", "scale": true, "level": ""},
	"exchange": {"max": 1, "cost": {"cement":400,"furniture":200,"paper":300}, "tech": "exchange", "need": "", "scale": true, "level": ""}, "school": {"max": 3, "cost": {"timber":150,"cement":60,"paper":80}, "tech": "", "need": "", "scale": true, "level": ""},
	"college": {"max": 2, "cost": {"cement":250,"paper":250,"machinery":30}, "tech": "steam_eng", "need": "", "scale": true, "level": ""}, "silo": {"max": 2, "cost": {"timber":300,"cement":200}, "tech": "", "need": "", "scale": true, "level": ""},
	"water": {"max": 2, "cost": {"cement":500,"timber":300,"steel":100,"machinery":30}, "tech": "antisep", "need": "", "scale": true, "level": ""}, "power": {"max": 2, "cost": {"steel":200,"machinery":120,"cement":200}, "tech": "dynamo", "need": "", "scale": true, "level": ""},
	"police": {"max": 2, "cost": {"timber":150,"cement":100,"clothes":40}, "tech": "", "need": "", "scale": true, "level": ""}, "court": {"max": 2, "cost": {"timber":200,"cement":200,"furniture":100}, "tech": "", "need": "", "scale": true, "level": ""},
	"worship": {"max": 2, "cost": {"cement":300,"timber":250,"furniture":100}, "tech": "", "need": "", "scale": true, "level": ""}, "theatre": {"max": 2, "cost": {"cement":400,"furniture":300,"paper":100}, "tech": "realism", "need": "", "scale": true, "level": ""},
	"press": {"max": 2, "cost": {"machinery":40,"paper":200,"timber":100}, "tech": "telegraph", "need": "", "scale": true, "level": ""},
}

var _selection: Array[String] = []
var _queued_ids: Array = []
var _project := ""
var _preview: Callable
var exec_command: Callable
var _view: Dictionary = {}
var _review: Dictionary = {}
var _title := Label.new()
var _detail := Label.new()
var _review_button := Button.new()
var _confirm_button := Button.new()
var _undo_button := Button.new()
var _clear_button := Button.new()
var _works_button := Button.new()
var _actions := HFlowContainer.new()


func _ready() -> void:
	for label in [_title, _detail]:
		label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		add_child(label)
	_add_project_picker()
	# The action buttons wrap onto a second row so the panel still fits 640x360 at 125% text.
	add_child(_actions)
	_add_button(_review_button, "Review orders", review_selection)
	_add_button(_confirm_button, "Confirm orders", confirm_review)
	_add_button(_undo_button, "Undo all queued", undo_queued)
	_add_button(_clear_button, "Clear selection", clear_selection)
	_add_button(_works_button, "Open Works", func(): works_requested.emit())
	_works_button.hide()
	_refresh()


## PLAY2c (#2077): the projects open at month 0 with no tech, plus the railway.
const PICKER_PROJECTS := ["rail", "fort", "uni", "hosp", "barracks", "bank", "school", "silo", "police", "court", "worship"]


## One button per project; the names come from the string table (BUILD_<ID>).
func _add_project_picker() -> void:
	var picker := HFlowContainer.new()
	add_child(picker)
	for project: String in PICKER_PROJECTS:
		var button := Button.new()
		button.text = tr("BUILD_" + project.to_upper())
		button.custom_minimum_size = Vector2(88, 44)
		button.pressed.connect(choose_project.bind(project, button.text))
		picker.add_child(button)


func configure(preview: Callable, command: Callable) -> void:
	_preview = preview
	exec_command = command
	clear_selection()


## The live CampaignView: construction projects, province rail levels, prices and the nation.
func set_campaign_view(view: Dictionary) -> void:
	_view = view
	if not _preview.is_valid():
		_preview = Callable(self, "_live_preview")
	_refresh()


func choose_project(project: String, display_name: String) -> void:
	_project = project
	_title.text = display_name
	clear_selection()


func toggle_province(province: String, refusal: String = "") -> void:
	if _project.is_empty():
		return
	if province in _selection:
		_selection.erase(province)
	else:
		if refusal.is_empty() and not _view.is_empty():
			refusal = _refusal(_project, province)
		if refusal.is_empty():
			_selection.append(province)
		else:
			_detail.text = refusal
			return
	_selection_updated()


func clear_selection() -> void:
	_selection.clear()
	_selection_updated()


func review_selection() -> void:
	if _selection.is_empty() or not _preview.is_valid():
		return
	_review = _read_preview()
	_refresh()
	_show_estimate()
	var refusals: Array = _review.get("refusals", [])
	if not refusals.is_empty():
		_detail.text += "\n" + "\n".join(PackedStringArray(refusals))


func _read_preview() -> Dictionary:
	var snapshot: Dictionary = _preview.call(_project, _selection.duplicate())
	return snapshot.duplicate(true)


func _show_estimate(prefix: String = "") -> void:
	var total := 0.0
	var materials := {}
	for order: Dictionary in _review.get("orders", []):
		total += float(order.get("estimate", 0))
		var quantities: Dictionary = order.get("materials", {})
		for good: String in quantities:
			materials[good] = materials.get(good, 0.0) + float(quantities[good])

	var lines := PackedStringArray(["Estimated total at today's prices: £%.2f" % total])
	var goods := materials.keys()
	goods.sort()
	for good in goods:
		lines.append("%s: %s" % [str(good), materials[good]])
	if total > float(_review.get("treasury", INF)) * 0.25:
		lines.append("This batch exceeds 25% of the treasury.")
	lines.append("Materials are bought as delivered, so the final bill follows the market.")
	_detail.text = prefix + "\n".join(lines)


func confirm_review() -> void:
	if _review.is_empty() or not exec_command.is_valid():
		return
	var current := _read_preview()
	if current != _review:
		_review = current
		_refresh()
		_show_estimate("Things changed since you reviewed the orders. Review the updated estimate.\n")
		return
	var orders: Array = _review.get("orders", [])
	var skipped := int(_review.get("skipped", 0))
	var preview_refusals: Array = _review.get("refusals", [])
	_review.clear()
	_queued_ids.clear()
	var started := 0
	var refusals := PackedStringArray()
	for reason in preview_refusals:
		refusals.append(str(reason))
	for order: Dictionary in orders:
		var command: Dictionary = order["command"].duplicate()
		var result: Dictionary = exec_command.call(command)
		if not result.get("ok", false) and result.get("full", false) and command["kind"] == "building":
			command = order["command"].duplicate()
			command["kind"] = "queue"
			result = exec_command.call(command)
		if not result.get("ok", false):
			skipped += 1
			refusals.append(result.get("why", "The order could not be placed."))
		elif command["kind"] == "queue":
			_queued_ids.append(result["queue_id"])
		else:
			started += 1
	clear_selection()
	_works_button.show()
	_detail.text = "Started %d, queued %d, skipped %d" % [started, _queued_ids.size(), skipped]
	if not refusals.is_empty():
		_detail.text += "\n" + "\n".join(refusals)


func undo_queued() -> void:
	if not exec_command.is_valid():
		return
	var remaining := []
	var removed := 0
	for id in _queued_ids:
		var result: Dictionary = exec_command.call({"kind": "queueRemove", "id": id})
		if result.get("ok", false):
			removed += 1
		else:
			remaining.append(id)
	_queued_ids = remaining
	_refresh()
	_detail.text = "Removed %d queued orders." % removed
	if not remaining.is_empty():
		_detail.text += " %d could not be removed." % remaining.size()


## Active construction projects in a province, from the live CampaignView.
func construction_rows(province_id: String) -> Array:
	var construction: Variant = _view.get("construction", {})
	if construction is Dictionary:
		var buildings: Variant = construction.get("buildings", {})
		if buildings is Dictionary:
			var rows: Variant = buildings.get(province_id, [])
			if rows is Array:
				return rows.duplicate(true)
	return []


## Queue, active and completed counts for the Works page.
func works_summary() -> Dictionary:
	var construction: Dictionary = _view.get("construction", {})
	var active := 0
	for rows: Variant in (construction.get("buildings", {}) as Dictionary).values():
		active += (rows as Array).size()
	return {"queued": (construction.get("queue", []) as Array).size(),
		"building": active, "ledger": (construction.get("ledger", {}) as Dictionary).size()}


## railMax(c): civ or reform e3 gives level 1, then the best rail effect among the open technologies.
func rail_max() -> int:
	var nation: Dictionary = _view.get("nation", {})
	var limit := 1 if bool(nation.get("civ", false)) else 0
	var tech: Variant = nation.get("tech", {})
	if tech is Dictionary:
		for key in tech.keys():
			limit = maxi(limit, int(RAIL_TECHS.get(str(key), 0)))
	return limit


func _selection_updated() -> void:
	_works_button.hide()
	_review.clear()
	_refresh()
	_detail.text = "%d selected" % _selection.size()
	selection_changed.emit(_selection.duplicate())


func _refresh() -> void:
	_review_button.visible = _preview.is_valid() and not _selection.is_empty()
	_confirm_button.visible = exec_command.is_valid() and not _review.get("orders", []).is_empty()
	_clear_button.visible = not _selection.is_empty()
	_undo_button.visible = exec_command.is_valid() and not _queued_ids.is_empty()


func _add_button(button: Button, caption: String, action: Callable) -> void:
	button.custom_minimum_size.y = 44
	button.text = caption
	button.pressed.connect(action)
	_actions.add_child(button)


func _live_preview(project: String, provinces: Array[String]) -> Dictionary:
	var orders: Array[Dictionary] = []
	var refusals: Array[String] = []
	var skipped := 0
	for province_id in provinces:
		var province := _province(province_id)
		if province.is_empty():
			skipped += 1
			refusals.append("Unknown province.")
			continue
		var order := _order_for(project, province)
		if not order.get("ok", false):
			skipped += 1
			refusals.append(str(order.get("why", "The order cannot be placed.")))
			continue
		orders.append({
			"command": order["command"],
			"estimate": order["estimate"],
			"materials": order["materials"],
		})
	return {
		"treasury": float(_view.get("treasury", 0.0)),
		"month": int(_view.get("month", 0)),
		"orders": orders,
		"skipped": skipped,
		"refusals": refusals,
	}


func _order_for(project: String, province: Dictionary) -> Dictionary:
	if project == "rail":
		var rail := _rail_can(province)
		if not rail.get("ok", false):
			return rail
		return {
			"ok": true,
			"command": {"kind": "rail", "province": str(province.get("id", ""))},
			"materials": RAIL_COST.duplicate(),
			"estimate": _money(RAIL_COST),
		}
	var can := _bld_can(project, province)
	if not can.get("ok", false):
		return can
	var cost := _bld_cost(province, project)
	return {
		"ok": true,
		"command": {"kind": "building", "province": str(province.get("id", "")), "building": project},
		"materials": cost,
		"estimate": _money(cost),
	}


func _refusal(project: String, province_id: String) -> String:
	var province := _province(province_id)
	if province.is_empty():
		return "Unknown province."
	if project == "rail":
		return str(_rail_can(province).get("why", ""))
	if BLD.has(project):
		return str(_bld_can(project, province).get("why", ""))
	return ""


func _bld_can(project: String, province: Dictionary) -> Dictionary:
	var building: Dictionary = BLD[project]
	var tag := str(_nation().get("tag", ""))
	if str(province.get("owner", "")) != tag or str(province.get("controller", "")) != str(province.get("owner", "")):
		return {"ok": false, "why": HOLD_REFUSAL}
	if bool(province.get("waste", false)):
		return {"ok": false, "why": "Not possible here."}
	match str(building.get("need", "")):
		"sea":
			if not bool(province.get("sea", false)):
				return {"ok": false, "why": "Needs a coast."}
		"farm":
			if province.get("farm") == null:
				return {"ok": false, "why": "Needs farmland."}
		"mine":
			if province.get("mine") == null:
				return {"ok": false, "why": "Needs a mine."}
		"rail":
			if int(province.get("rail", 0)) < 1:
				return {"ok": false, "why": "Needs a railway here first."}
	if _level(province, project) >= int(building.get("max", 2)):
		return {"ok": false, "why": "At the highest level."}
	var tech := str(building.get("tech", ""))
	if not tech.is_empty() and not (_nation().get("tech", {}) as Dictionary).has(tech):
		return {"ok": false, "why": "Needs " + tech + "."}
	if _building(province, "bld", project):
		return {"ok": false, "why": "Already under construction."}
	return {"ok": true}


func _rail_can(province: Dictionary) -> Dictionary:
	var tag := str(_nation().get("tag", ""))
	if str(province.get("owner", "")) != tag or str(province.get("controller", "")) != str(province.get("owner", "")):
		return {"ok": false, "why": HOLD_REFUSAL}
	var limit := rail_max()
	if int(province.get("rail", 0)) >= limit:
		return {"ok": false, "why": ("Our technology allows railways up to level %d." % limit) if limit > 0 else NO_RAIL_REFUSAL}
	if _building(province, "rail", ""):
		return {"ok": false, "why": "Already under construction."}
	return {"ok": true}


func _bld_cost(province: Dictionary, project: String) -> Dictionary:
	var building: Dictionary = BLD[project]
	var factor := 1.0
	if bool(building.get("scale", false)):
		factor = 1.0 + 0.4 * float(_level(province, project))
	var cost := {}
	for good in (building["cost"] as Dictionary).keys():
		cost[good] = roundi(float(building["cost"][good]) * factor)
	return cost


func _level(province: Dictionary, project: String) -> int:
	var building: Dictionary = BLD[project]
	var field := str(building.get("level", ""))
	if not field.is_empty():
		return int(province.get(field, 0))
	var levels: Variant = province.get("bx", {})
	if levels is Dictionary:
		return int(levels.get(project, 0))
	return 0


func _money(cost: Dictionary) -> float:
	var prices: Variant = (_view.get("world", {}) as Dictionary).get("price", {})
	var total := 0.0
	for good in cost.keys():
		if prices is Dictionary:
			total += float(cost[good]) * float(prices.get(good, 0.0))
	return total


func _province(province_id: String) -> Dictionary:
	var provinces: Variant = _view.get("provinces", [])
	if provinces is Array:
		for entry: Variant in provinces:
			if entry is Dictionary and str(entry.get("id", "")) == province_id:
				return entry
	return {}


func _nation() -> Dictionary:
	var nation: Variant = _view.get("nation", {})
	return nation if nation is Dictionary else {}


func _building(province: Dictionary, kind: String, project: String) -> bool:
	for row: Variant in construction_rows(str(province.get("id", ""))):
		if not (row is Dictionary):
			continue
		if str(row.get("k", "")) != kind:
			continue
		if project.is_empty() or str(row.get("b", "")) == project:
			return true
	return false



