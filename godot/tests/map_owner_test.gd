extends SceneTree

const MAP_INDEX := "res://map/generated/province_index.json"
const MAP_TINT := "res://map/generated/tint.json"
var failures: Array[String] = []


class CountingMap extends "res://map/map.gd":
	var owner_calls := 0

	func change_owner(province: int, owner: int) -> void:
		owner_calls += 1
		super.change_owner(province, owner)


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	if not FileAccess.file_exists(MAP_INDEX):
		_expect(false, "Bake the province map with godot/map/bake_shapes.py first")
		_finish(null)
		return
	var metadata: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(MAP_INDEX))
	if not metadata.has("owner_tags"):
		_expect(false, "province_index.json has no owner_tags")
		_finish(null)
		return
	root.size = Vector2i(915, 412)
	var map := CountingMap.new()
	root.add_child(map)
	await process_frame
	_check_owners(map, metadata)
	_check_map_places(map)
	_finish(map)


func _check_owners(map: CountingMap, metadata: Dictionary) -> void:
	var tags: Array = metadata.owner_tags
	var palette: Array = metadata.palette
	var unowned := palette.size() - 1
	_expect(tags.size() == palette.size(), "owner_tags and palette sizes differ")
	_expect(str(tags[0]) == "" and str(tags[tags.size() - 1]) == "", "owner_tags ends must be empty")
	var tinted := {}
	var tint_data: Variant = JSON.parse_string(FileAccess.get_file_as_string(MAP_TINT)) if FileAccess.file_exists(MAP_TINT) else {}
	if tint_data is Dictionary:
		for tag in tint_data.get("shapes", {}):
			tinted[str(tag)] = true
	var counts := {}
	for index in map.province_index.size():
		var sim := str(map.province_index[index].get("sim", ""))
		if sim == "":
			continue
		counts[sim] = int(counts.get(sim, 0)) + 1
	var chosen := ""
	var fallback := ""
	for sim in counts:
		if not _untinted(map, sim, tinted):
			continue
		if fallback == "":
			fallback = sim
		if int(counts[sim]) >= 2 and _sim_owner(map, sim) not in [0, unowned]:
			chosen = sim
			break
	if chosen == "":
		for sim in counts:
			if int(counts[sim]) >= 2 and _untinted(map, sim, tinted):
				chosen = sim
				break
	if chosen == "":
		chosen = fallback
	_expect(chosen != "", "no untinted sim province found")
	if chosen == "":
		return
	var shape_indices: Array[int] = []
	for index in map.province_index.size():
		if str(map.province_index[index].get("sim", "")) == chosen:
			shape_indices.append(index)
	var before: Array[int] = []
	for index in map.province_index.size():
		before.append(int(map.province_index[index].owner))
	var current := before[shape_indices[0]]
	var target_index := -1
	var target_tag := ""
	for index in range(1, tags.size() - 1):
		if str(tags[index]) != "" and index != current:
			target_index = index
			target_tag = str(tags[index])
			break
	_expect(target_index > 0, "no other nation tag to recolour with")
	if target_index < 0:
		return
	var expected_changed := 0
	for index in shape_indices:
		if before[index] != target_index:
			expected_changed += 1
	var view := {"provinces": [{"id": chosen, "owner": target_tag}]}
	map.owner_calls = 0
	map.set_campaign_view(view)
	_expect(map.owner_calls == expected_changed,
		"recolour called change_owner %d times, expected %d" % [map.owner_calls, expected_changed])
	for index in map.province_index.size():
		var want := target_index if chosen == str(map.province_index[index].get("sim", "")) else before[index]
		_expect(int(map.province_index[index].owner) == want, "wrong owner at shape %d" % index)
	for index in shape_indices:
		var pixel := roundi(map.land._owner_image.get_pixel(index + 1, 0).r * 255.0)
		_expect(pixel == target_index, "drawn owner pixel at shape %d is %d" % [index, pixel])
		if map.land.fill_owner.size() > index:
			_expect(int(map.land.fill_owner[index]) == target_index, "land owner at shape %d not repainted" % index)

	map.owner_calls = 0
	map.set_campaign_view(view)
	_expect(map.owner_calls == 0, "same view called change_owner %d times" % map.owner_calls)

	var unknown_calls := 0
	for index in shape_indices:
		if int(map.province_index[index].owner) != unowned:
			unknown_calls += 1
	map.owner_calls = 0
	map.set_campaign_view({"provinces": [{"id": chosen, "owner": "not-a-nation"}], "month": 2})
	_expect(map.owner_calls == unknown_calls,
		"unknown tag called change_owner %d times, expected %d" % [map.owner_calls, unknown_calls])
	for index in shape_indices:
		_expect(int(map.province_index[index].owner) == unowned, "unknown tag not unowned at shape %d" % index)
		var pixel := roundi(map.land._owner_image.get_pixel(index + 1, 0).r * 255.0)
		_expect(pixel == unowned, "unknown tag drawn pixel at shape %d is %d" % [index, pixel])

	map.owner_calls = 0
	map.set_campaign_view({"month": 3})
	_expect(map.owner_calls == 0, "view without provinces changed owners")
	for index in shape_indices:
		_expect(int(map.province_index[index].owner) == unowned, "view without provinces changed an owner")

	map.set_campaign_view(view)
	map.owner_calls = 0
	map.set_campaign_view({"provinces": [{"id": chosen, "owner": null}]})
	_expect(map.owner_calls == shape_indices.size(), "null owner called change_owner %d times" % map.owner_calls)
	for index in shape_indices:
		_expect(int(map.province_index[index].owner) == unowned, "null owner not unowned at shape %d" % index)


func _check_map_places(map: CountingMap) -> void:
	var expected := {
		"ADE": "YEM", "ADN": "ANK", "ANH": "DRE", "AZR": "TEH", "BSB": "ODE", "BSR": "BAG",
		"CHP": "SCL", "CMB": "BKK", "CRT": "SAL", "CUZ": "LIM", "DIY": "BAG", "DOB": "SOF",
		"DOM": "HAI", "FLA": "BRU", "GUY": "CCS", "GVA": "ZUR", "GZH": "KUN", "GZS": "KUN",
		"HAM": "HNV", "HES": "STU", "HNL": "CAN", "HSA": "RIY", "ICE": "COP", "JVC": "JAV",
		"KSL": "DRE", "KUE": "KUN", "MCK": "HNV", "MIN": "STL", "MNP": "ASM", "MOD": "TUS",
		"MRV": "BOH", "NMX": "SFO", "NRR": "STO", "PAN": "BOG", "PFZ": "MUN", "PGO": "AVA",
		"PIC": "PAR", "PRM": "TUS", "RMG": "ROM", "SAP": "RIO", "SAV": "PIE", "SHN": "AVA",
		"SUC": "LPZ", "SUL": "JAV", "SYL": "ASM", "TAI": "FUZ", "THE": "SAL", "TYR": "VIE",
		"VIS": "MNL", "VLD": "IRK", "YAK": "IRK", "YEN": "IRK",
		"CIS": "DEL", "LUX": "BRU", "MLY": "MLY", "WAU": "WAU", "RUP": "RUP", "SIN": "SIN",
	}
	for map_id in expected:
		var want := str(expected[map_id])
		var found := false
		for index in map.province_index.size():
			var record: Dictionary = map.province_index[index]
			if str(record.get("tag", "")) != map_id:
				continue
			found = true
			_expect(str(record.get("sim", "")) == want,
				"map place %s is %s, expected %s" % [map_id, str(record.get("sim", "")), want])
		_expect(found, "map place %s not found" % map_id)


func _sim_owner(map: CountingMap, sim: String) -> int:
	for index in map.province_index.size():
		if str(map.province_index[index].get("sim", "")) == sim:
			return int(map.province_index[index].owner)
	return -1


func _untinted(map: CountingMap, sim: String, tinted: Dictionary) -> bool:
	for index in map.province_index.size():
		if str(map.province_index[index].get("sim", "")) == sim:
			if tinted.has(str(map.province_index[index].get("tag", ""))):
				return false
	return true


func _expect(ok: bool, message: String) -> void:
	if not ok:
		failures.append(message)


func _finish(map: CountingMap) -> void:
	if map != null:
		map.free()
	for failure in failures:
		push_error(failure)
	print("map_owner_test: %d failure(s)" % failures.size())
	quit(1 if not failures.is_empty() else 0)
