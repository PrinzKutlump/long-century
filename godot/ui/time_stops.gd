extends RefCounted
## Round 5d: which new war or danger should stop the clock. Reads only the published CampaignView, so the
## simulation is untouched. A trouble is told once; it may stop time again only after QUIET months without it.

const ALERTS = preload("res://ui/nation_alerts.gd")
const QUIET := 12  # months a trouble must be gone before it counts as new

var _seen: Dictionary = {}  # trouble key -> last month it was there
var _country := ""


## Rows of {title, detail} for troubles that have just begun, most urgent first. The first view of a
## campaign (new or loaded) only notes what is already going on.
func check(view: Dictionary, from: Object) -> Array:
	var me := str(view.get("country", ""))
	var nation: Dictionary = view.get("nation", {})
	if me.is_empty() or nation.is_empty():
		return []
	var seeding := me != _country
	if seeding:
		_seen.clear()
		_country = me
	var month := int(view.get("month", 0))
	var present: Array = []  # {key, title, detail}
	_wars(present, view, nation, me, from)
	_revolt(present, view, me, from)
	_money(present, view, nation, month, from)
	var out: Array = []
	for trouble: Dictionary in present:
		var key: String = trouble["key"]
		if not seeding and (not _seen.has(key) or month - int(_seen[key]) > QUIET):
			out.append(trouble)
		_seen[key] = month
	return out


## A war declared on us, and enemy land troops in (or holding) our provinces.
func _wars(present: Array, view: Dictionary, nation: Dictionary, me: String, from: Object) -> void:
	var ours: Array = nation.get("war", [])
	var attacks: Array = []
	for war: Variant in (view.get("world", {}) as Dictionary).get("wars", []):
		if not war is Dictionary or not war.get("id") in ours:
			continue
		var attackers: Array = war.get("att", [])
		var defending: bool = me in war.get("def", [])
		var others: Array = attackers if defending else war.get("def", [])
		if defending and not attackers.is_empty():
			present.append({"key": "war:%s" % war.get("id"), "war": str(war.get("id")), "title": from.tr("UI_STOP_WAR"),
				"detail": from.tr("UI_STOP_WAR_WHY") % ALERTS._name(view, str(attackers[0]))})
		var invaded := {}  # province name -> the enemy there
		var landed := {}
		for unit: Variant in view.get("units", []):
			if unit is Dictionary and str(unit.get("owner", "")) in others and not unit.get("naval", false):
				landed[str(unit.get("loc", ""))] = str(unit.get("owner", ""))
		for province: Variant in view.get("provinces", []):
			if str(province.get("owner", "")) != me:
				continue
			var holder := str(province.get("controller", ""))
			var id := str(province.get("id", ""))
			if holder in others or landed.has(id):
				invaded[str(province.get("name", id))] = holder if holder in others else str(landed[id])
		if invaded.is_empty():
			continue
		var place: String = invaded.keys()[0]
		var enemy: String = ALERTS._name(view, str(invaded[place]))
		var why: String = from.tr("UI_STOP_ATTACK_WHY") % [enemy, place]
		if invaded.size() > 1:
			why = from.tr("UI_STOP_ATTACK_MANY") % [enemy, invaded.size()]
		attacks.append({"key": "attack:%s" % war.get("id"), "title": from.tr("UI_STOP_ATTACK"), "detail": why})
	present.append_array(attacks)


## Rebel troops in our provinces, or provinces they hold. One trouble however many places rise.
func _revolt(present: Array, view: Dictionary, me: String, from: Object) -> void:
	var risen := {}
	for unit: Variant in view.get("units", []):
		if unit is Dictionary and unit.get("rebel", false):
			risen[str(unit.get("loc", ""))] = true
	var places: Array = []
	for province: Variant in view.get("provinces", []):
		if str(province.get("owner", "")) != me:
			continue
		if str(province.get("controller", "")) == ALERTS.REBELS or risen.has(str(province.get("id", ""))):
			places.append(str(province.get("name", "")))
	if places.is_empty():
		return
	var why: String = from.tr("UI_STOP_REVOLT_WHY") % places[0]
	if places.size() > 1:
		why = from.tr("UI_STOP_REVOLT_MANY") % places.size()
	present.append({"key": "revolt", "title": from.tr("UI_STOP_REVOLT"), "detail": why})


## The treasury is losing money and lasts URGENT_MONTHS at most. It stays the same trouble until the
## treasury is safe again (LOW_MONTHS or better).
func _money(present: Array, view: Dictionary, nation: Dictionary, month: int, from: Object) -> void:
	var months: int = ALERTS._months_of_money(view, nation)
	if months < 0:
		return
	if months > ALERTS.URGENT_MONTHS:
		if months <= ALERTS.LOW_MONTHS and _seen.has("money"):
			_seen["money"] = month
		return
	var why: String = from.tr("UI_STOP_MONEY_WHY") % months
	if months <= 1:
		why = from.tr("UI_STOP_MONEY_ONE" if months == 1 else "UI_STOP_MONEY_NONE")
	present.append({"key": "money", "title": from.tr("UI_STOP_MONEY"), "detail": why})
