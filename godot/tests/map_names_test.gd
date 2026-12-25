extends SceneTree

## Every nation name sits on that nation's own land (#2127): the baked points and what is drawn.

const MAP = preload("res://map/map.tscn")

var _failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	root.size = Vector2i(915, 412)
	var map = MAP.instantiate()
	root.add_child(map)
	await process_frame
	var nations: Array = map.land.labels.filter(func(label): return int(label.k) == 1)
	_expect(nations.size() > 50, "expected the nation labels, got %d" % nations.size())
	for label: Dictionary in nations:
		_expect(map.land.on_own_land.call(label, Vector2(label.x, label.y)), "%s name point is off its land" % label.t)
	var by_tag := {}
	for label: Dictionary in nations:
		by_tag[label.g] = label
	for factor in [1.0, 3.0, 5.0, 7.0]:
		map._zoom_at(Vector2(457, 206), map.fit_scale * factor / map.zoom)
		var placed: Array = map.land.placed_names()
		_expect(not placed.is_empty(), "no names at zoom %.0f" % factor)
		if factor < 7.0:
			var flagged: int = placed.filter(func(name): return name.flag != null).size()
			_expect(flagged * 4 >= placed.size() * 3, "only %d of %d nation names carry a flag at %.0fx" % [flagged, placed.size(), factor])
		for name: Dictionary in placed:
			var point: Vector2 = name.rect.get_center() / map.zoom
			_expect(map.land.on_own_land.call(by_tag[name.tag], point), "%s drawn off its land at %.0fx" % [name.tag, factor])
	# Corsica and Sardinia once counted as Tunis, which put its name beside Italy.
	for island in [["CRS", "FRA"], ["SRD", "SAR"]]:
		var found: Array = map.province_index.filter(func(record): return record.tag == island[0])
		_expect(found.size() == 1 and found[0].owner_tag == island[1], "%s should belong to %s" % island)
	print("map_names_test: %d failure(s)" % _failures.size())
	quit(mini(_failures.size(), 1))


func _expect(ok: bool, message: String) -> void:
	if not ok:
		_failures.append(message)
		push_error(message)
