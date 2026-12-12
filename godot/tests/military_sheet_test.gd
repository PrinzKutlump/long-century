extends SceneTree

const SHEET = preload("res://ui/military_sheet.gd")


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(preload("res://ui/strings.en.translation"))
	var sheet := SHEET.new()
	root.add_child(sheet)
	sheet.show_campaign({
		"country": "HOME",
		"nation": {"we": 12.5, "recq": [{"k": "inf"}]},
		"world": {"wars": [
			{"att": ["OTHER"], "def": ["HOME"], "ws": 8.5},
			{"att": ["FOE"], "def": ["OTHER"], "ws": 99},
		]},
		"units": [
			{"owner": "HOME", "kinds": {"inf": 3, "mg": 1, "cav": 2, "art": 1}},
			{"owner": "HOME", "naval": true, "kinds": {"frig": 5}},
			{"owner": "OTHER", "kinds": {"inf": 9}},
		],
	})

	var passed := true
	for viewport in [Vector2i(915, 412), Vector2i(640, 360)]:
		sheet.size = Vector2(viewport)
		await process_frame
		await process_frame
		var rows := sheet.get_child(0)
		var values: Array[String] = []
		for row: HBoxContainer in rows.get_children():
			values.append(row.get_child(1).text)
			passed = passed and row.size.x <= viewport.x and row.size.y >= 44
		passed = passed and values == ["4", "2", "1", "13 of 100", "1", "-8"]

	if not passed:
		push_error("Military values or landscape layout did not match expectations")
	print("Military summary check: ", "pass" if passed else "fail")
	quit(0 if passed else 1)
