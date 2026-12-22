extends SceneTree

## CLK2b (#1456): CampaignHost clock driver advances by GameClock rules and stops at cards.

const TITLE = preload("res://ui/title.tscn")
const SHELL = preload("res://ui/shell.tscn")
var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	change_scene_to_packed(TITLE)
	await scene_changed
	var host := root.get_node_or_null("CampaignHost")
	if host == null:
		_fail("campaign host was not started")
		return

	var clock: Dictionary = host.call("ClockState")
	_expect(int(clock.get("speed", 0)) == 1 and bool(clock.get("paused", false)), "fresh host should start at speed 1 paused")
	var month := _month(host)
	var paused_step: Dictionary = host.call("ClockStep", 100.0)
	_expect(not bool(paused_step.get("advanced", true)), "paused ClockStep must not advance")
	_expect(not bool(paused_step.get("card", true)), "paused ClockStep must not report a card")
	_expect(_month_from_step(paused_step, month) == month, "paused ClockStep must leave month unchanged")
	var paused_view: Dictionary = paused_step.get("view", {})
	_expect(paused_view.is_empty(), "paused ClockStep must return an empty view")

	host.call("ClockResume")
	var short_step: Dictionary = host.call("ClockStep", 3.9)
	_expect(not bool(short_step.get("advanced", true)), "3.9 seconds at speed 1 must not advance")
	_expect(_month_from_step(short_step, month) == month, "short ClockStep must leave month unchanged")
	var short_view: Dictionary = short_step.get("view", {})
	_expect(short_view.is_empty(), "short ClockStep must return an empty view")
	var due_step: Dictionary = host.call("ClockStep", 4.0)
	_expect(bool(due_step.get("advanced", false)), "4.0 seconds at speed 1 must advance")
	_expect(_month_from_step(due_step) == month + 1, "4.0 seconds should advance exactly one month")
	month += 1

	host.call("ClockSetSpeed", 3)
	var fast_step: Dictionary = host.call("ClockStep", 1.0)
	_expect(bool(fast_step.get("advanced", false)), "1.0 second at speed 3 must advance")
	_expect(_month_from_step(fast_step) == month + 1, "speed 3 step should advance exactly one month")
	month += 1
	host.call("ClockSetSpeed", 1)

	var viewport := SubViewport.new()
	viewport.size = Vector2i(915, 412)
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	viewport.add_child(shell)
	shell.set_process(false)
	var idle_step: Dictionary = shell.clock_step_now(0.0)
	_expect(not bool(idle_step.get("card", true)), "a zero-second step must not report a card")
	_expect(not _card_shown(shell), "a non-card stop must not show the decision card")

	var played := 0
	var stopped_at_card := false
	for _index in range(200):
		var before := _month(host)
		var step: Dictionary = shell.clock_step_now(4.0)
		if bool(step.get("card", false)):
			stopped_at_card = true
			var state: Dictionary = host.call("ClockState")
			_expect(bool(state.get("paused", false)), "a card must pause the clock")
			_expect(_card_shown(shell), "a card stop must show the decision card without a tap")
			break
		_expect(bool(step.get("advanced", false)), "an unpaused due step must advance")
		_expect(not _card_shown(shell), "a non-card stop must not show the decision card")
		var after := _month_from_step(step)
		_expect(after == before + 1, "each loop step must advance month by exactly 1")
		played += 1
	if stopped_at_card:
		var frozen := _month(host)
		var after_card: Dictionary = host.call("ClockStep", 100.0)
		_expect(not bool(after_card.get("advanced", true)), "after a card, a further step must not advance")
		_expect(_month_from_step(after_card) == frozen, "after a card, month must stay frozen")
		print("clock_driver_test: stopped at card after %d months" % played)
	else:
		_expect(false, "a card must stop the clock within 200 months")
		print("clock_driver_test: played %d months with no card" % played)

	for failure in failures:
		push_error(failure)
	print("clock_driver_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _card_shown(shell: Node) -> bool:
	var card: Variant = shell.get("_event_card")
	return card is Control and (card as Control).visible


func _month(host: Node) -> int:
	return int(host.call("GetCampaignView").get("month", -1))


func _month_from_step(step: Dictionary, unchanged: int = -1) -> int:
	var view: Dictionary = step.get("view", {})
	if view.is_empty():
		return unchanged
	return int(view.get("month", -1))


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)


func _fail(reason: String) -> void:
	push_error(reason)
	quit(1)
