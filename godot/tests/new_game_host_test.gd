extends SceneTree

const TITLE = preload("res://ui/title.tscn")
## The month-0 pins of sim/LongCentury.Tests/NewGameMonthZeroTests.cs, which moved with the
## start-money fix (B600, 23 Dec 2026). The old JS-dump values 69727f19... and 787897ad... no longer apply.
const HASH7 := "c7589c9a3bbf6a77500c032615d4a2e79c56c5c1783c5317397a649b2b0db604"
const HASH11 := "1690cb067b32be8274dad5bec9946e3409b1a1e1f343578a8f4058699db10cbf"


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
		_fail("seed 7 month 0 does not match the pinned C# hash")
		return
	host.call("StartNewGame", 11)
	if host.call("GetCoreHash") != HASH11:
		_fail("seed 11 month 0 does not match the pinned C# hash")
		return
	print("New-game host test passed")
	quit(0)


func _fail(reason: String) -> void:
	push_error(reason)
	quit(1)
