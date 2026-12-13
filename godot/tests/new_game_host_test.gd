extends SceneTree

const TITLE = preload("res://ui/title.tscn")
const HASH7 := "69727f191ab31203d186f1007d745102c84bdd7a11afc25da8647bce39a44a2c"
const HASH11 := "787897ad20bcdce8b1648eacfcfefdace50a660a62b390910f9cf9bb7e771076"


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	change_scene_to_packed(TITLE)
	await scene_changed
	var host: Node = root.get_node_or_null("CampaignHost")
	if host == null:
		_fail("campaign host was not started")
		return
	host.call("StartNewGame", 7)
	if host.call("GetCoreHash") != HASH7:
		_fail("seed 7 month 0 does not match the JS dump")
		return
	host.call("StartNewGame", 11)
	if host.call("GetCoreHash") != HASH11:
		_fail("seed 11 month 0 does not match the JS dump")
		return
	print("New-game host test passed")
	quit(0)


func _fail(reason: String) -> void:
	push_error(reason)
	quit(1)
