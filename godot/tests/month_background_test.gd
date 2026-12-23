extends SceneTree

## The month runs on a worker thread (B601): the screen gets control back at once, anything that
## reads the game waits for the month, and the result is the same as the old one-call step.

var _failures := 0


func _initialize() -> void:
	# A script error stops _run before it can quit; without this the run never ends (it stalled CI).
	create_timer(60.0).timeout.connect(func() -> void:
		push_error("timed out")
		quit(1))
	call_deferred("_run")


func _run() -> void:
	var host = root.get_node("CampaignHost")
	host.call("StartNewGame", 7)
	host.call("ClockResume")
	host.call("ClockStep", 4.0)
	var expected: String = host.call("GetCoreHash")

	host.call("StartNewGame", 7)
	host.call("ClockResume")
	var clock := Time.get_ticks_usec()
	var started: Dictionary = host.call("ClockPoll", 4.0)
	var start_ms := (Time.get_ticks_usec() - clock) / 1000.0
	_expect(started.has("started") and not started.advanced, "a due month should start in the background")
	_expect(host.call("GetCoreHash") == expected, "the background month gave a different state")
	var done: Dictionary = host.call("ClockPoll", 0.0)
	_expect(done.advanced and int(done.view.month) == 1, "the finished month was not handed back")
	var after: Dictionary = host.call("ClockPoll", 0.0)
	_expect(not after.advanced and after.view.is_empty(), "the month was handed back twice")

	# Run on to a card: it is sent once, not rebuilt every frame while it waits.
	var cards := 0
	for i in 400:
		var step: Dictionary = host.call("ClockPoll", 4.0)
		if step.card:
			cards = 1
			break
		host.call("GetCoreHash")  # waits for the month just started
	_expect(cards == 1, "no card arrived")
	var repeat: Dictionary = host.call("ClockPoll", 4.0)
	_expect(not repeat.card and repeat.view.is_empty(), "an open card was sent again")
	_expect(host.call("ClockStep", 4.0).card, "ClockStep must still report the open card")
	print("month_background_test: start took %.2f ms, %d failure(s)" % [start_ms, _failures])
	quit(mini(_failures, 1))


func _expect(ok: bool, message: String) -> void:
	if not ok:
		_failures += 1
		push_error(message)
