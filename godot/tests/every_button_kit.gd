extends SceneTree

## The tools behind every_button_test.gd (C9, #2215). Read that file first; you should not need to change this one.

const SHELL := preload("res://ui/shell.tscn")
const ENGLISH := preload("res://ui/strings.en.translation")
const SIZE := Vector2i(915, 412)
const SLOT := "slot_3"  # scratch saves of the test; what was there before is put back at the end
const MARK := "slot_2"

var host: Node
var shell: Control
var failures: Array[String] = []
var pressed_orders := {}  # "kind:law", "action:ally" ... every order a button was checked for
var checks := 0
var _saved_files := {}


func begin() -> void:
	Input.set_emulate_touch_from_mouse(true)
	TranslationServer.add_translation(ENGLISH)
	root.size = SIZE
	root.content_scale_size = SIZE
	host = root.get_node("CampaignHost")
	_keep_saves()


func finish(title: String) -> void:
	_restore_saves()
	for failure in failures:
		push_error(failure)
	print("%s: %d button checks, %d failure(s)" % [title, checks, failures.size()])
	quit(0 if failures.is_empty() else 1)


func expect(condition: bool, message: String) -> bool:
	if not condition:
		failures.append(message)
		print("FAIL ", message)
	return condition


## A fresh campaign as `tag`, on the real game screen.
func start(tag: String, game_seed: int = 7) -> void:
	if is_instance_valid(shell):
		shell.free()
		await frames(2)
	host.call("StartNewGame", game_seed, tag)
	shell = SHELL.instantiate()
	root.add_child(shell)
	await show_state()


## Gives the screen the game as it is now.
func show_state() -> void:
	shell.set_sheet_open(false)
	shell.set_campaign_view(host.call("GetCampaignView"))
	await frames(3)


func view() -> Dictionary:
	return host.call("GetCampaignView")


func nation() -> Dictionary:
	return view()["nation"]


## An order given by the test itself, to set a scene up. Not a button check.
func order(command: Dictionary) -> bool:
	return bool((host.call("ApplyOrder", command.duplicate()) as Dictionary).get("ok", false))


## Sets a field of a nation directly, to reach a button that would need years of play. Not a button check.
func give(tag: String, field: String, value: Variant) -> void:
	host.call("DebugSet", tag, field, value)


## Passes months, answering any decision card with its first choice.
func months(count: int) -> void:
	host.call("ClockSetSpeed", 1)
	var done := 0
	var tries := 0
	while done < count and tries < count * 4:
		tries += 1
		answer_cards()
		host.call("ClockResume")
		var step: Dictionary = host.call("ClockStep", 1000.0)
		if step.get("advanced", false):
			done += 1
	host.call("ClockPause")
	answer_cards()


func answer_cards() -> void:
	for attempt in 8:
		var decision: Variant = view().get("decision")
		if not decision is Dictionary or (decision as Dictionary).is_empty():
			return
		host.call("ChooseCard", str(decision["opts"][0]["k"]))


## Would the rules take this order now? The game is left as it was.
func accepted(command: Dictionary) -> bool:
	_save()
	var ok := order(command)
	_load()
	return ok


## The check for one order button.
##   what    a name for the failure message
##   open    opens the page from scratch and returns the button to touch (may await)
##   command the order this button must send, written here by hand, not read from the screen
##   changed func(before_view, after_view) -> bool: the thing the player pressed it for happened
## The game after the touch must be exactly the game after `command`, and nothing else.
func press(what: String, open: Callable, command: Dictionary, changed: Callable = Callable()) -> void:
	await _check(what, open, command, changed, false)


## A button the rules answer with "no": nothing may change.
func press_refused(what: String, open: Callable, command: Dictionary, changed: Callable = Callable()) -> void:
	await _check(what, open, command, changed, true)


func _check(what: String, open: Callable, command: Dictionary, changed: Callable, refused: bool) -> void:
	checks += 1
	pressed_orders["kind:" + str(command["kind"])] = true
	if command.has("action"):
		pressed_orders["action:" + str(command["action"])] = true
	_save()
	_load()
	var taken := order(command)
	var wanted: String = host.call("GetCoreHash")
	expect(taken != refused, "%s: the rules %s the order %s, so this check proves nothing"
		% [what, "took" if taken else "refused", command])
	_load()
	await show_state()
	var button: Button = await open.call()
	if not expect(button != null, "%s: no button to touch" % what):
		return
	var before_view := view()
	var before: String = host.call("GetCoreHash")
	if not await tap(button, what):
		return
	var after: String = host.call("GetCoreHash")
	expect(after == wanted, "%s: the button did not do what %s does%s"
		% [what, command, " (nothing changed)" if after == before else ""])
	if refused:
		expect(after == before, "%s: a refused order changed the game" % what)
	if changed.is_valid():
		expect(bool(changed.call(before_view, view())), "%s: the expected change is not there" % what)


## A real finger: down, up, on the middle of the button. False when the button never heard it.
func tap(button: Button, what: String) -> bool:
	await frames(12)  # a sliding panel comes to rest
	if not expect(is_instance_valid(button) and button.is_visible_in_tree(), "%s: the button is not on screen" % what):
		return false
	var list := button.get_parent()
	while list != null and not list is ScrollContainer:
		list = list.get_parent()
	while list != null:  # scroll every list above it until the button shows
		if list is ScrollContainer:
			(list as ScrollContainer).ensure_control_visible(button)
			await frames(3)
		list = list.get_parent()
	if not expect(not button.disabled, "%s: the button is greyed out (%s)" % [what, button.tooltip_text]):
		return false
	var heard := [false]
	var listener := func() -> void: heard[0] = true
	button.pressed.connect(listener)
	var at := root.get_final_transform() * (button.get_global_transform_with_canvas() * (button.size / 2.0))
	for down: bool in [true, false]:
		var touch := InputEventScreenTouch.new()
		touch.pressed = down
		touch.position = at
		Input.parse_input_event(touch)
		await frames(2)
	await frames(3)
	if is_instance_valid(button) and button.pressed.is_connected(listener):
		button.pressed.disconnect(listener)
	return expect(heard[0], "%s: the touch never reached the button at %s" % [what, at])


func frames(count: int) -> void:
	for index in count:
		await process_frame


## The open page, by its name in ui/shell_pages.gd.
func page(id: String) -> Control:
	shell.open_campaign_page(id)
	await frames(3)
	return shell._campaign_page


## The first visible button under `from` with this node name.
func named(from: Node, node_name: String) -> Button:
	return from.find_child(node_name, true, false) as Button


## The visible buttons under `from` with this caption, top to bottom.
func captioned(from: Node, caption: String) -> Array:
	return from.find_children("*", "Button", true, false).filter(func(button: Node) -> bool:
		return (button as Button).text == caption and (button as Button).is_visible_in_tree())


## The first button after the label that starts with `words`, for rows that are not named.
func button_beside(from: Node, words: String, caption: String) -> Button:
	for label: Node in from.find_children("*", "Label", true, false):
		if not (label as Label).text.begins_with(words):
			continue
		for button: Node in label.get_parent().find_children("*", "Button", true, false):
			if (button as Button).text == caption:
				return button
	return null


## Keep this moment of the game, to come back to it with rewind().
func remember() -> void:
	_save(MARK)


func rewind() -> void:
	_load(MARK)


func _save(slot: String = SLOT) -> void:
	var result: Dictionary = host.call("SaveGame", slot, "every button test")
	expect(bool(result.get("ok", false)), "the scratch save failed: %s" % result.get("why", ""))


func _load(slot: String = SLOT) -> void:
	var result: Dictionary = host.call("LoadGame", slot)
	expect(bool(result.get("ok", false)), "the scratch save did not load: %s" % result.get("why", ""))


func _keep_saves() -> void:
	for slot: String in ["autosave", SLOT, MARK]:
		for end: String in [".lcsave", ".lcsave.bak"]:
			var path := "user://saves/" + slot + end
			_saved_files[path] = FileAccess.get_file_as_bytes(path) if FileAccess.file_exists(path) else null


func _restore_saves() -> void:
	for path: String in _saved_files:
		if _saved_files[path] == null:
			DirAccess.remove_absolute(ProjectSettings.globalize_path(path))
		else:
			FileAccess.open(path, FileAccess.WRITE).store_buffer(_saved_files[path])
