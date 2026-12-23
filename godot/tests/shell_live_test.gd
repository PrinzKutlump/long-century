extends SceneTree

## PLAY3 (#2076): live event choices, date and treasury gauges on the shell.

const SHELL = preload("res://ui/shell.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")

var _failures: Array[String] = []

func _initialize() -> void:
	call_deferred("_run")

func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	var host := root.get_node_or_null("CampaignHost")
	if host == null:
		_fail("campaign host was not started")
		_finish()
		return
	host.call("StartNewGame", 7)
	var viewport := SubViewport.new()
	viewport.size = Vector2i(915, 412)
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	viewport.add_child(shell)
	shell.set_process(false)
	await process_frame
	_check_start(shell, host)
	_check_month_13(shell, host)
	await _check_card_and_resume(shell, host)
	viewport.free()
	_finish()

func _check_start(shell: Node, host: Node) -> void:
	var view: Dictionary = host.call("GetCampaignView")
	shell.call("set_campaign_view", view)
	var date_label := shell.get_node("TopStrip/Gauges/DateValue") as Label
	var treasury_label := shell.get_node("TopStrip/Gauges/TreasuryValue") as Label
	_expect(date_label.text == "January 1836", "month 0 date differs: " + date_label.text)
	_expect(treasury_label.text == _pounds(float(view["treasury"])),
		"month 0 treasury differs: " + treasury_label.text)

func _check_month_13(shell: Node, host: Node) -> void:
	host.call("ClockSetSpeed", 1)
	host.call("ClockResume")
	var previous: Dictionary = host.call("GetCampaignView")
	for _month in range(13):
		previous = host.call("GetCampaignView")
		var step: Dictionary = shell.call("clock_step_now", 4.0)
		_expect(bool(step.get("advanced", false)), "month step did not advance")
	var view: Dictionary = host.call("GetCampaignView")
	_expect(int(view.get("month", -1)) == 13, "expected month 13, got %s" % view.get("month", -1))
	var date_label := shell.get_node("TopStrip/Gauges/DateValue") as Label
	_expect(date_label.text == "February 1837", "month 13 date differs: " + date_label.text)
	var treasury_label := shell.get_node("TopStrip/Gauges/TreasuryValue") as Label
	var change := roundi(float(view["treasury"])) - roundi(float(previous["treasury"]))
	var expected_money := _pounds(float(view["treasury"]))
	if int(previous.get("month", -1)) == 12:
		var sign_text := "+" if change >= 0 else "-"
		expected_money += " (%s%s)" % [sign_text, _pounds(absi(change)).trim_prefix("£")]
	_expect(treasury_label.text == expected_money,
		"month 13 treasury differs: " + treasury_label.text + " != " + expected_money)

func _check_card_and_resume(shell: Node, host: Node) -> void:
	var card_view: Dictionary = {}
	for _index in range(200):
		var step: Dictionary = shell.call("clock_step_now", 4.0)
		if bool(step.get("card", false)):
			card_view = step.get("view", {})
			break
	_expect(not card_view.is_empty(), "no card appeared")
	if card_view.is_empty():
		return
	await process_frame
	var card := shell.get("_event_card") as Control
	_expect(card != null and card.visible, "card was not shown")
	if card == null:
		return
	var buttons := card.find_children("*", "Button", true, false)
	_expect(buttons.size() >= 4, "card buttons missing")
	if buttons.size() < 4:
		return
	(buttons[buttons.size() - 1] as Button).pressed.emit()
	_expect(not card.visible, "lay aside did not hide the card")
	var waiting := shell.find_child("DecisionWaiting", true, false) as Button
	_expect(waiting != null and waiting.visible, "Decision waiting rail button is not shown")
	if waiting != null:
		_expect(waiting.size.y >= 44, "Decision waiting button is too small")
	var frozen := int(host.call("GetCampaignView").get("month", -1))
	var blocked: Dictionary = shell.call("clock_step_now", 100.0)
	_expect(not bool(blocked.get("advanced", true)), "clock advanced while decision set aside")
	_expect(int(host.call("GetCampaignView").get("month", -1)) == frozen, "month changed while set aside")
	_expect(not card.visible, "set-aside card reopened by a clock step")
	if waiting != null:
		waiting.pressed.emit()
	_expect(card.visible, "Decision waiting did not reopen the card")
	await process_frame
	card.emit_signal("choice_confirmed", "stale-option")
	_expect(card.visible, "refused choice closed the card")
	var error_label := shell.find_child("ChoiceUnavailable", true, false) as Label
	_expect(error_label != null and error_label.visible, "refusal message is missing")
	if error_label != null:
		_expect(error_label.text == "That choice is no longer available.", "refusal message text differs")
	var decision: Dictionary = card_view.get("decision", {})
	var options: Array = decision.get("opts", [])
	_expect(not options.is_empty(), "card has no options")
	if options.is_empty():
		return
	var picked: Array[String] = []
	shell.connect("campaign_choice_requested", func(id: String): picked.append(id))
	var fresh := card.find_children("*", "Button", true, false)
	fresh[0].pressed.emit()
	fresh[2].pressed.emit()
	var expected_id := str(options[0].get("k", ""))
	_expect(picked.has(expected_id), "campaign_choice_requested did not forward the chosen option")
	_expect(not card.visible, "confirmed choice left the card open")
	var chosen_view: Dictionary = host.call("GetCampaignView")
	_expect(chosen_view.get("decision") == null, "host still has a decision after choosing")
	_expect(int(chosen_view.get("month", -1)) == frozen, "choosing changed the month")
	var next: Dictionary = shell.call("clock_step_now", 4.0)
	_expect(bool(next.get("advanced", false)), "clock did not resume after the card")
	_expect(int(host.call("GetCampaignView").get("month", -1)) == frozen + 1,
		"month did not increase after choosing")

## The old header's short form (moneyS in src/ui.js): £49k, £1.0k, £2.4M.
func _pounds(amount: float) -> String:
	var value := absf(amount)
	var out := str(roundi(value))
	if value >= 1e6:
		out = ("%.0f" if value >= 1e7 else "%.1f") % (value / 1e6) + "M"
	elif value >= 1e4:
		out = "%dk" % roundi(value / 1e3)
	elif value >= 1e3:
		out = "%.1fk" % (value / 1e3)
	return ("-£" if amount < 0 and roundi(amount) != 0 else "£") + out

func _expect(condition: bool, message: String) -> void:
	if not condition:
		_failures.append(message)

func _fail(reason: String) -> void:
	_failures.append(reason)

func _finish() -> void:
	for failure in _failures:
		push_error(failure)
	print("shell_live_test: %d failure(s)" % _failures.size())
	quit(0 if _failures.is_empty() else 1)
