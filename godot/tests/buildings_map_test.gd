extends SceneTree

const LAYER = preload("res://map/buildings.gd")


func _initialize() -> void:
	var layer := LAYER.new()
	layer.setup([
		{"sim": "LON", "tag": "LON_2", "centre": [5, 5]},
		{"sim": "LON", "tag": "LON", "centre": [100, 100]},
	])
	var view := {
		"provinces": [{"id": "LON", "fort": 1, "rail": 2, "port": 1, "factories": 2}],
		"construction": {
			"buildings": {"LON": [{"k": "bld", "b": "power"}, {"k": "rail"}]},
			"completedBuildings": {"LON": {"court": 1}},
			"greatWorks": [
				{"id": "capital", "province": "LON", "inProgress": false},
				{"id": "fair1910", "province": "LON", "inProgress": true},
			],
		},
	}
	layer.set_campaign_view(view)
	var kinds: Array = layer.markers.map(func(marker): return marker.kind)
	var passed := kinds == ["factories", "factories", "rail", "rail", "fort", "port", "court", "power", "rail", "capital", "fair1910"]
	if passed:
		passed = layer.markers[0].position == Vector2(86, 113)
		passed = passed and not layer.markers[6].in_progress and layer.markers[7].in_progress
		passed = passed and layer.markers[9].great_work and layer.markers[10].in_progress
	layer.set_campaign_view({})
	passed = passed and layer.markers.is_empty()
	layer.free()
	if not passed:
		push_error("Building markers did not match the campaign view")
	print("Building marker check: ", "pass" if passed else "fail")
	quit(0 if passed else 1)
