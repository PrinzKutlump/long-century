extends RefCounted
## B609: the Works basket, the plan shown at Review and the tools that tick boxes (src/ui8.js bmPlan,
## src/ui9.js wbBulk). Ticking never spends money. The figures are CampaignHost.MenuData("works").

var orders: Array = []  # {k, p, why}
var data: Dictionary = {}


func has(kind: String, province: String) -> bool:
	return _find(kind, province) >= 0


func _find(kind: String, province: String) -> int:
	for index in orders.size():
		if orders[index]["k"] == kind and orders[index]["p"] == province:
			return index
	return -1


func add(kind: String, province: String, why := "") -> bool:
	if has(kind, province):
		return false
	orders.append({"k": kind, "p": province, "why": why})
	return true


func toggle(kind: String, province: String) -> void:
	var index := _find(kind, province)
	if index >= 0:
		orders.remove_at(index)
	elif str(cell(kind, province).get("st", "")) == "can":
		add(kind, province)


func ticked(kind: String) -> int:
	return orders.filter(func(order): return order["k"] == kind).size()


func kinds_count() -> int:
	var seen := {}
	for order: Dictionary in orders:
		seen[order["k"]] = true
	return seen.size()


func province(id: String) -> Dictionary:
	for row: Dictionary in data.get("provinces", []):
		if row["id"] == id:
			return row
	return {}


func cell(kind: String, id: String) -> Dictionary:
	return province(id).get("cells", {}).get(kind, {})


func kind_row(kind: String) -> Dictionary:
	for row: Dictionary in data.get("kinds", []):
		if row["k"] == kind:
			return row
	return {}


func free_slots() -> int:
	return maxi(0, int(data.get("slots", 0)) - int(data.get("active", 0)))


## What Review shows and Confirm issues: each tick with its cost, and whether it starts, queues or is skipped.
func plan() -> Dictionary:
	var order_of: Array = []
	for order: Dictionary in orders:
		if not order["k"] in order_of:
			order_of.append(order["k"])
	var rows: Array = []
	var materials := {}
	var estimate := 0.0
	var first := 0.0
	var started := 0
	var queued := 0
	var skipped := 0
	var returns := 0.0
	var free := free_slots()
	for kind: String in order_of:
		var info := kind_row(kind)
		for order: Dictionary in orders:
			if order["k"] != kind:
				continue
			var here := province(order["p"])
			var at: Dictionary = here.get("cells", {}).get(kind, {})
			if str(at.get("st", "")) != "can":
				rows.append({"k": kind, "p": order["p"], "pn": here.get("n", order["p"]), "state": "skip",
					"why": str(at.get("txt", ""))})
				skipped += 1
				continue
			var state := "start"
			if kind != "rail":
				if free > 0:
					free -= 1
				else:
					state = "queue"
			var cost := float(at.get("cost", 0))
			var months := int(info.get("months", 10))
			rows.append({"k": kind, "p": order["p"], "pn": here["n"], "state": state, "cost": cost,
				"level": int(at.get("lv", 0)), "months": months, "val": at.get("val"), "why": order["why"]})
			estimate += cost
			returns += float(at.get("val", 0) if at.get("val") != null else 0)
			if state == "start":
				started += 1
				first += cost / maxf(1.0, months)
			else:
				queued += 1
			var needs: Dictionary = at.get("C", {})
			for good: String in needs:
				materials[good] = float(materials.get(good, 0.0)) + float(needs[good])
	var signature := PackedStringArray()
	for row: Dictionary in rows:
		signature.append("%s:%s:%s" % [row["k"], row["p"], row["state"]])
	var treasury := float(data.get("treasury", 0.0))
	return {"rows": rows, "materials": materials, "estimate": estimate, "returns": returns,
		"started": started, "queued": queued, "skipped": skipped, "after": treasury - first,
		"large": estimate > 0.0 and estimate > 0.25 * maxf(0.0, treasury), "signature": "|".join(signature)}


## Select all eligible, or with a level every province still below it.
func select_all(kind: String, below := -1) -> int:
	var added := 0
	for row: Dictionary in data.get("provinces", []):
		var at: Dictionary = row["cells"].get(kind, {})
		if str(at.get("st", "")) != "can" or (below >= 0 and int(at["lv"]) >= below):
			continue
		if add(kind, row["id"]):
			added += 1
	return added


## Every unticked building with a money return, best payback first.
func best_list() -> Array:
	var list: Array = []
	for row: Dictionary in data.get("provinces", []):
		for kind: String in row["cells"]:
			var at: Dictionary = row["cells"][kind]
			if kind != "rail" and str(at.get("st", "")) == "can" and at.get("yrs") != null \
					and not has(kind, row["id"]):
				list.append({"k": kind, "p": row["id"], "pn": row["n"], "yrs": float(at["yrs"]),
					"cost": float(at["cost"]), "net": float(at["net"]), "why": str(at.get("why", ""))})
	list.sort_custom(func(a, b):
		if not is_equal_approx(a["yrs"], b["yrs"]):
			return a["yrs"] < b["yrs"]
		if not is_equal_approx(a["cost"], b["cost"]):
			return a["cost"] < b["cost"]
		return a["pn"] < b["pn"])
	return list


func _buildings_in_basket() -> int:
	return plan()["rows"].filter(func(row): return row["state"] != "skip" and row["k"] != "rail").size()


## Best value within an amount: returns how many were ticked.
func best_within(limit: float) -> int:
	var estimate: float = plan()["estimate"]
	var room := free_slots() + 10 - _buildings_in_basket()
	var added := 0
	for pick: Dictionary in best_list():
		if added >= room:
			break
		if estimate + pick["cost"] > limit + 0.000001:
			continue
		if add(pick["k"], pick["p"], pick["why"]):
			estimate += pick["cost"]
			added += 1
	return added


func fill_slots() -> int:
	var room := free_slots() - _buildings_in_basket()
	var added := 0
	for pick: Dictionary in best_list():
		if added >= room:
			break
		if add(pick["k"], pick["p"], pick["why"]):
			added += 1
	return added


## "20000" or "20k" typed by the player; a negative number when it is not an amount.
static func parse_money(text: String) -> float:
	var clean := text.to_lower().replace("£", "").replace(",", "").replace(" ", "")
	var scale := 1.0
	if clean.ends_with("k"):
		scale = 1e3
	elif clean.ends_with("m"):
		scale = 1e6
	if scale > 1.0:
		clean = clean.left(-1)
	return float(clean) * scale if clean.is_valid_float() else -1.0
