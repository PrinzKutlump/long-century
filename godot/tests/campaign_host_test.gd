extends SceneTree

const TITLE = preload("res://ui/title.tscn")


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	change_scene_to_packed(TITLE)
	await scene_changed
	var host := root.get_node_or_null("CampaignHost")
	if host == null:
		_fail("campaign host was not started")
		return
	var before: Dictionary = host.call("GetCampaignView")
	if not before.has("treasury"):
		_fail("campaign was not loaded")
		return
	var core: String = str(host.call("GetCampaignCore"))
	if core.sha256_text() != "69727f191ab31203d186f1007d745102c84bdd7a11afc25da8647bce39a44a2c":
		_fail("new game is not the C# seed-7 month 0")
		return
	var parsed: Variant = JSON.parse_string(core)
	if not parsed is Dictionary or int(parsed.get("t", -1)) != 0:
		_fail("new game did not start at month 0")
		return
	var settings := current_scene.find_child("Settings", true, false) as Button
	if settings == null:
		_fail("Settings button was not found")
		return
	settings.pressed.emit()
	var cheat := current_scene.find_child("CheatButton", true, false) as Button
	if OS.is_debug_build():
		if cheat == null:
			_fail("debug Settings is missing the treasury button")
			return
		for use in range(1, 4):
			cheat.pressed.emit()
			var view: Dictionary = host.call("GetCampaignView")
			if absf(view["treasury"] - before["treasury"] - 100000000 * use) > 0.000001:
				_fail("treasury did not increase by 100 million on press %d" % use)
				return
		var hint := current_scene.find_child("CheatHint", true, false) as Label
		if hint == null or hint.text != tr("UI_CHEAT_HINT") % [3, 300]:
			_fail("Settings did not display the live use count")
			return
	else:
		var adapter: Callable = current_scene.get("_exec_command")
		if cheat != null or adapter.is_valid():
			_fail("release title or Settings exposes the treasury cheat")
			return
	var treasury: float = host.call("GetCampaignView")["treasury"]
	change_scene_to_packed(TITLE)
	await scene_changed
	if root.get_node_or_null("CampaignHost") != host or host.call("GetCampaignView")["treasury"] != treasury:
		_fail("campaign state was lost on scene change")
		return
	print("Campaign host Settings test passed (debug build: %s)" % OS.is_debug_build())
	quit(0)


func _fail(reason: String) -> void:
	push_error(reason)
	quit(1)
