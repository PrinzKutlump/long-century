extends RefCounted
## The "Needs you now" list on the Nation summary (round 8, option A). Every entry comes from a real
## condition in the CampaignView, most urgent first:
## decision, rebels, occupied land, money nearly gone, coalition, blockade, war, war exhaustion,
## revolt brewing, money running low, debt near the lenders' limit, no research.

const PARTS = preload("res://ui/kit/parts.gd")
const REBELS := "REB"
const URGENT_MONTHS := 3
const LOW_MONTHS := 12
const CREDIT_MONTHS := 60  # as the sheet's credit limit
const DEBT_WARNING := 0.8
const WEARY := 50.0
const BLOCKADE_WARNING := 0.02
const BADLY := -25.0  # our war score
const INFAMY_WARNING := 19.0  # a coalition forms at 25
const REBEL_NAMES := {
	"rea": "NATION_REBEL_REA", "con": "NATION_REBEL_CON", "lib": "NATION_REBEL_LIB", "soc": "NATION_REBEL_SOC",
	"anl": "NATION_REBEL_ANL", "com": "NATION_REBEL_COM", "fas": "NATION_REBEL_FAS",
}


## Rows of {id, title, detail, button, go}. go is "decision", a tab of this page ("spending") or a
## shell page id. Text keys are translated through `from`.
static func find(view: Dictionary, from: Object) -> Array:
	var nation: Dictionary = view.get("nation", {})
	if nation.is_empty():
		return []
	var me := str(view.get("country", ""))
	var provinces: Array = view.get("provinces", [])
	var out: Array = []
	var decision: Variant = view.get("decision")
	if decision is Dictionary and not decision.is_empty():
		out.append(_row("decision", from.tr("NATION_NEED_DECISION"), str(decision.get("title", "")),
			from.tr("NATION_GO_ANSWER"), "decision"))
	_rebels(out, view, me, provinces, from)
	var enemies := _enemies(view, nation, me)
	_occupied(out, view, me, provinces, enemies, from)
	var months := _months_of_money(view, nation)
	if months >= 0 and months <= URGENT_MONTHS:
		out.append(_money(months, from))
	_coalition(out, view, me, from)
	var blockade: Variant = nation.get("blk")
	if blockade is Dictionary and float(blockade.get("share", 0)) > BLOCKADE_WARNING:
		out.append(_row("blockade", from.tr("NATION_NEED_BLOCKADE"), from.tr("NATION_NEED_BLOCKADE_WHY"),
			from.tr("NATION_GO_ARMY"), "mil"))
	if not enemies.is_empty():
		var theirs := 0
		for enemy: String in enemies:
			theirs += _brigades(view, enemy)
		var title: String = from.tr("NATION_NEED_WAR") % _name(view, enemies[0])
		if enemies.size() > 1:
			title = from.tr("NATION_NEED_WARS") % [_name(view, enemies[0]), enemies.size() - 1]
		var sides: String = from.tr("NATION_NEED_BRIGADES") % [theirs, _brigades(view, me)]
		if _war_score(view, nation, me) <= BADLY:
			sides = from.tr("NATION_NEED_BADLY")
		out.append(_row("war", title, sides, from.tr("NATION_GO_ARMY"), "mil"))
	var weary := float(nation.get("we", 0))
	if weary >= WEARY:
		out.append(_row("weary", from.tr("NATION_NEED_WEARY"), from.tr("NATION_NEED_WEARY_WHY") % roundi(weary),
			from.tr("NATION_GO_WORLD"), "dip"))
	_brewing(out, view, nation, provinces, from)
	if months > URGENT_MONTHS and months <= LOW_MONTHS:
		out.append(_money(months, from))
	var limit := maxf(500.0, float((nation.get("stat", {}) as Dictionary).get("inc", 0)) * CREDIT_MONTHS)
	var debt := float(nation.get("debt", 0))
	if debt > DEBT_WARNING * limit:
		out.append(_row("debt", from.tr("NATION_NEED_DEBT"), from.tr("NATION_NEED_DEBT_WHY") % roundi(debt / limit * 100.0),
			from.tr("NATION_TAB_SPEND"), "spending"))
	if _idle_research(view, nation):
		out.append(_row("research", from.tr("NATION_NEED_RESEARCH"), from.tr("NATION_NEED_RESEARCH_WHY"),
			from.tr("NATION_GO_RESEARCH"), "research"))
	return out


static func _row(id: String, title: String, detail: String, button: String, go: String) -> Dictionary:
	return {"id": id, "title": title, "detail": detail, "button": button, "go": go}


static func _rebels(out: Array, view: Dictionary, me: String, provinces: Array, from: Object) -> void:
	var risen := {}
	for unit: Variant in view.get("units", []):
		if unit is Dictionary and unit.get("rebel", false):
			risen[str(unit.get("loc", ""))] = true
	var places: Array = []
	for province: Variant in provinces:
		if str(province.get("owner", "")) != me:
			continue
		if str(province.get("controller", "")) == REBELS or risen.has(str(province.get("id", ""))):
			places.append(str(province.get("name", "")))
	if places.is_empty():
		return
	var detail: String = from.tr("NATION_NEED_REBELS_ONE") % places[0]
	if places.size() > 1:
		detail = from.tr("NATION_NEED_REBELS_MANY") % places.size()
	out.append(_row("rebels", from.tr("NATION_NEED_REBELS"), detail, from.tr("NATION_GO_ARMY"), "mil"))


static func _occupied(out: Array, view: Dictionary, me: String, provinces: Array, enemies: Array,
		from: Object) -> void:
	var held: Array = []
	var holder := ""
	for province: Variant in provinces:
		var controller := str(province.get("controller", ""))
		if str(province.get("owner", "")) == me and controller in enemies:
			held.append(str(province.get("name", "")))
			holder = controller
	if held.is_empty():
		return
	var detail: String = str(held[0])
	if held.size() > 1:
		detail = from.tr("NATION_NEED_HELD_MANY") % held.size()
	out.append(_row("occupied", from.tr("NATION_NEED_HELD") % _name(view, holder), detail,
		from.tr("NATION_GO_ARMY"), "mil"))


static func _coalition(out: Array, view: Dictionary, me: String, from: Object) -> void:
	var coalition: Variant = ((view.get("world", {}) as Dictionary).get("coalitions", {}) as Dictionary).get(me)
	if not coalition is Dictionary or (coalition.get("mem", []) as Array).is_empty():
		var infamy := float((view.get("nation", {}) as Dictionary).get("infamy", 0))
		if infamy >= INFAMY_WARNING:
			out.append(_row("infamy", from.tr("NATION_NEED_INFAMY"), from.tr("NATION_NEED_INFAMY_WHY") % roundi(infamy),
				from.tr("NATION_GO_WORLD"), "dip"))
		return
	out.append(_row("coalition", from.tr("NATION_NEED_COALITION"),
		from.tr("NATION_NEED_COALITION_WHY") % (coalition["mem"] as Array).size(), from.tr("NATION_GO_WORLD"), "dip"))


## The worst score, from our side, among the wars we are in.
static func _war_score(view: Dictionary, nation: Dictionary, me: String) -> float:
	var worst := 0.0
	var ours: Array = nation.get("war", [])
	for war: Variant in (view.get("world", {}) as Dictionary).get("wars", []):
		if war is Dictionary and war.get("id") in ours:
			var score := float(war.get("ws", 0)) * (1.0 if me in war.get("att", []) else -1.0)
			worst = minf(worst, score)
	return worst


## Tags on the other side of any war we are in.
static func _enemies(view: Dictionary, nation: Dictionary, me: String) -> Array:
	var out: Array = []
	var ours: Array = nation.get("war", [])
	for war: Variant in (view.get("world", {}) as Dictionary).get("wars", []):
		if not war is Dictionary or not war.get("id") in ours:
			continue
		var other: Array = war.get("def", []) if me in war.get("att", []) else war.get("att", [])
		for tag: Variant in other:
			if not str(tag) in out:
				out.append(str(tag))
	return out


## Whole months the treasury lasts at this month's loss, or -1 when money is not running out.
static func _months_of_money(view: Dictionary, nation: Dictionary) -> int:
	var net := float((nation.get("stat", {}) as Dictionary).get("net", 0))
	if net >= 0:
		return -1
	return floori(maxf(0.0, float(view.get("treasury", 0))) / -net)


static func _money(months: int, from: Object) -> Dictionary:
	var title: String = from.tr("NATION_NEED_MONEY") % months
	if months == 1:
		title = from.tr("NATION_NEED_MONEY_ONE")
	elif months == 0:
		title = from.tr("NATION_NEED_MONEY_NONE")
	return _row("money", title, from.tr("NATION_NEED_MONEY_WHY"), from.tr("NATION_TAB_SPEND"), "spending")


## A movement as strong as the uprising threshold (Politics.Uprisings in the sim) can rise any month.
static func _brewing(out: Array, view: Dictionary, nation: Dictionary, provinces: Array, from: Object) -> void:
	var need := maxf(80.0, float((nation.get("stat", {}) as Dictionary).get("pop", 0)) * 0.004)
	for movement: Variant in (view.get("politics", {}) as Dictionary).get("movements", []):
		if not movement is Dictionary or float(movement.get("n", 0)) < need:
			continue
		var shares: Dictionary = movement.get("pv", {})
		var place := ""
		var most := -1.0
		for id: String in shares:
			if float(shares[id]) > most:
				most = float(shares[id])
				place = id
		for province: Variant in provinces:
			if str(province.get("id", "")) == place:
				place = str(province.get("name", place))
				break
		var key := str(movement.get("key", ""))
		var kind := key.substr(2)
		var who: String = from.tr(REBEL_NAMES.get(kind, "NATION_REBEL_OTHER"))
		if key.begins_with("N:"):
			who = from.tr("NATION_REBEL_NATIONAL") % kind.capitalize()
		out.append(_row("brewing", from.tr("NATION_NEED_BREWING"),
			from.tr("NATION_NEED_BREWING_WHY") % [who, place], from.tr("NATION_GO_REFORM"), "pol"))
		return  # the strongest one stands for the rest


static func _idle_research(view: Dictionary, nation: Dictionary) -> bool:
	if not nation.has("res") and not nation.has("resQ"):
		return false
	var current: Variant = nation.get("res")
	var queue: Variant = nation.get("resQ")
	if (current != null and str(current) != "") or (queue is Array and not queue.is_empty()):
		return false
	for tech: Variant in (view.get("research", {}) as Dictionary).get("techs", []):
		if tech is Dictionary and tech.get("available", false) and not tech.get("known", false):
			return true
	return false


static func _brigades(view: Dictionary, tag: String) -> int:
	var total := 0
	for unit: Variant in view.get("units", []):
		if unit is Dictionary and str(unit.get("owner", "")) == tag \
				and not unit.get("naval", false) and not unit.get("rebel", false):
			total += int(unit.get("count", 0))
	return total


static func _name(view: Dictionary, tag: String) -> String:
	var names: Dictionary = view.get("nationNames", {})
	if names.has(tag):
		return str(names[tag])
	for row: Variant in view.get("ledger", []):
		if row is Dictionary and str(row.get("tag", "")) == tag:
			return str(row.get("name", tag))
	return tag
