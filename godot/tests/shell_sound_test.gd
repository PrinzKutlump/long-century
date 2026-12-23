extends SceneTree

## PLAY7 (#2088): shell sound cues. Each trigger plays its cue, at most one cue per frame,
## the most important cue wins, and no music is started.

const SHELL = preload("res://ui/shell.tscn")
const SHELL_CUES = preload("res://ui/shell_cues.gd")

var _failures: Array[String] = []


class StubAudio extends Node:
	var played: Array[String] = []
	var music_started := false

	func play_cue(cue_name: String) -> bool:
		played.append(cue_name)
		return true

	func set_level(_value: float) -> void:
		pass

	func update_music(_year: int, _at_war: bool = false, _infamy: float = 0.0, _crisis: bool = false, _top: int = 0) -> void:
		music_started = true


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	_check_priority()
	_check_war_cues()
	await _check_shell()
	_finish()


func _check_priority() -> void:
	_expect(SHELL_CUES.pick({}) == "", "empty pending picks nothing")
	_expect(SHELL_CUES.pick({"tick": true, "bell": true}) == "bell", "bell beats tick")
	_expect(SHELL_CUES.pick({"tap": true, "seal": true}) == "seal", "seal beats tap")
	_expect(SHELL_CUES.pick({"drum": true, "victory": true}) == "drum", "drum beats victory")
	_expect(SHELL_CUES.pick({"victory": true, "bell": true}) == "victory", "victory beats bell")


func _check_war_cues() -> void:
	var before := _view("GBR", [], 3)
	var with_war := _view("GBR", [_war("GBR", "FRA", 1836)], 3)
	_expect(SHELL_CUES.war_cues({}, with_war).is_empty(), "no cue without a previous view")
	_expect(SHELL_CUES.war_cues(before, with_war) == ["drum"], "new war with the player plays drum")
	_expect(SHELL_CUES.war_cues(with_war, with_war).is_empty(), "same war again plays nothing")
	var not_ours := _view("GBR", [_war("RUS", "PRU", 1836)], 3)
	_expect(SHELL_CUES.war_cues(before, not_ours).is_empty(), "war without the player plays nothing")
	var won := _view("GBR", [], 4)
	_expect(SHELL_CUES.war_cues(with_war, won) == ["victory"], "war ends with a gained province plays victory")
	var lost := _view("GBR", [], 2)
	_expect(SHELL_CUES.war_cues(with_war, lost).is_empty(), "war ends without a gain plays nothing")


func _check_shell() -> void:
	var viewport := SubViewport.new()
	viewport.size = Vector2i(915, 412)
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	viewport.add_child(shell)
	await process_frame
	var stub := StubAudio.new()
	var old: Node = shell.get("_audio")
	shell.set("_audio", stub)
	if is_instance_valid(old):
		old.free()

	var button := Button.new()
	shell.add_child(button)
	await process_frame
	button.pressed.emit()
	await process_frame
	_expect(stub.played == ["tap"], "a button press plays tap once, got %s" % [stub.played])

	stub.played.clear()
	shell.call("request_cue", "tick")
	shell.call("request_cue", "bell")
	await process_frame
	_expect(stub.played == ["bell"], "tick and bell in one frame play only bell, got %s" % [stub.played])

	stub.played.clear()
	shell.call("request_cue", "tick")
	await process_frame
	_expect(stub.played == ["tick"], "tick alone plays tick, got %s" % [stub.played])
	await process_frame
	_expect(stub.played == ["tick"], "a cue is not replayed in the next frame")
	_expect(not stub.music_started, "no music is started by the shell")

	stub.played.clear()
	shell.call("set_campaign_view", _view("GBR", [], 3))
	shell.call("set_campaign_view", _view("GBR", [_war("GBR", "FRA", 1836)], 3))
	await process_frame
	_expect(stub.played == ["drum"], "a new war with the player plays drum, got %s" % [stub.played])
	shell.queue_free()
	viewport.queue_free()


func _view(country: String, wars: Array, provinces_owned: int) -> Dictionary:
	var provinces: Array = []
	for index in range(provinces_owned):
		provinces.append({"id": "P%d" % index, "owner": country})
	provinces.append({"id": "OTHER", "owner": "RUS"})
	return {"country": country, "month": 1836, "treasury": 0.0, "provinces": provinces,
		"world": {"wars": wars}, "decision": null}


func _war(attacker: String, defender: String, start: int) -> Dictionary:
	return {"att": [attacker], "def": [defender], "start": start, "ws": 0.0}


func _expect(condition: bool, message: String) -> void:
	if not condition:
		_failures.append(message)


func _finish() -> void:
	for failure in _failures:
		push_error(failure)
	print("shell_sound_test: %d failure(s)" % _failures.size())
	quit(0 if _failures.is_empty() else 1)
