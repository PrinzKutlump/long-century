extends SceneTree

## PLAY8 (#2089): a headless playthrough. The Ottomans, January 1836 to January 1846.
## It presses the controls a player presses: New game, OTT, Start, speed 3, Pause (resume),
## answers every card with its first option, one tax, one research order, one build
## order, one reform pass, every menu page once each year, 20 provinces tapped, a save in
## month 60, the main menu and Continue. It fails when the month does not advance for
## 10 clock steps in a row while no card is open.
## Run: godot --headless --path godot --script res://tests/playthrough_test.gd
## Set PLAYTHROUGH_SHOTS to a folder to save screenshots at months 0, 60 and 120.

const TITLE := preload("res://ui/title.tscn")
const ENGLISH := preload("res://ui/strings.en.translation")
const PAGE_TABLE := preload("res://ui/shell_pages.gd")
const TARGET_MONTH := 120
const SAVE_MONTH := 60
const TAP_COUNT := 20
const STUCK_LIMIT := 10
const STEP_LIMIT := 3000

var failures: Array[String] = []
var cards_answered := 0
var sweeps := 0
var _shell: Node
var _host: Node
var _shot_dir := ""
var _done := {}
var _sweep_month := -1
var _pages_opened := {}


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	_host = root.get_node_or_null("CampaignHost")
	if _host == null:
		_fail("campaign host was not started")
		_finish()
		return
	_shot_dir = OS.get_environment("PLAYTHROUGH_SHOTS")
	var title := TITLE.instantiate()
	root.add_child(title)
	current_scene = title
	await _frames(2)
	_press(title, "NewGame")
	await _frames(2)
	var picker := title.find_child("NationPicker", true, false)
	if picker == null:
		_fail("New game did not open the nation picker")
		_finish()
		return
	_press(picker, "Row_OTT")
	_press(picker, "Start")
	if not await _wait_for_shell():
		_fail("Start did not open the shell")
		_finish()
		return
	_shell.set_process(false)
	for i in 3:
		await process_frame  # the first-game guide appears; a player who knows the game skips it
	var skip := _shell.find_child("BubbleButton", true, false) as Button
	if skip != null and skip.is_visible_in_tree():
		skip.pressed.emit()
	_press(_shell, "SpeedBar/Speed3")
	_press(_shell, "SpeedBar/Pause")
	_expect(not bool(_host.call("ClockState").get("paused", true)), "Pause did not resume the clock")
	_expect(_month() == 0, "a new Ottoman game did not start in January 1836")
	_save_shot(0)
	await _play()
	if _month() >= TARGET_MONTH:
		_save_shot(TARGET_MONTH)
		_expect(_month() == TARGET_MONTH, "the playthrough did not reach January 1846")
		await _return_to_continue()
	_check_pages()
	_expect(cards_answered > 0, "no event card appeared in 10 years")
	_finish()


## The main loop: answer cards, sweep menus once a year, act once in the year, step the clock.
func _play() -> void:
	var stuck := 0
	for _step in range(STEP_LIMIT):
		if _month() >= TARGET_MONTH:
			return
		await process_frame
		var card := _open_card()
		if card != null:
			var before := failures.size()
			await _answer_card(card)
			if failures.size() > before:
				return
			stuck = 0
			continue
		if _month() % 12 == 0 and _month() != _sweep_month:
			_sweep_month = _month()
			sweeps += 1
			await _sweep_pages()
		_do_month_actions()
		_host.call("ClockResume")  # war or a revolt stops the clock; a player presses Resume
		var step: Dictionary = _shell.call("clock_step_now", 4.0)
		if bool(step.get("advanced", false)) or bool(step.get("card", false)):
			stuck = 0
		else:
			stuck += 1
			if stuck >= STUCK_LIMIT:
				_fail("month %d did not advance for %d clock steps with no card open" % [_month(), stuck])
				return
	_fail("the playthrough ran out of steps at month %d" % _month())


func _do_month_actions() -> void:
	if _month() >= 1:
		_once("tax", _change_tax)
		_once("research", _order_research)
		_once("build", _order_build)
		_once("reform", _pass_reform)
	if _month() >= 6:
		_once("tap", _tap_provinces)
	if _month() >= SAVE_MONTH:
		_once("save", _save_game)


func _once(key: String, action: Callable) -> void:
	if _done.has(key):
		return
	_done[key] = true
	_close_sheet()
	action.call()
	_close_sheet()


func _change_tax() -> void:
	if not _show_page("nat"):
		return
	_press(_shell, "Taxes")
	_press(_shell.get("sheet_host"), "TaxRate0Plus")


func _order_research() -> void:
	if not _show_page("research"):
		return
	var button := _find_button(_shell.get("sheet_host"), func(b: Button) -> bool: return not b.disabled and b.text != "")
	_expect(button != null, "research page has no order to press")
	if button != null:
		button.pressed.emit()
		_expect(_shell.get("sheet_host").find_child("OrderResult", true, false) != null, "research order showed no result")


func _order_build() -> void:
	if not _show_page("build"):
		return
	var project := _find_button(_shell.get("sheet_host"), func(b: Button) -> bool: return not b.disabled and b.text != "")
	_expect(project != null, "build page has no project to choose")
	if project != null:
		project.pressed.emit()


func _pass_reform() -> void:
	if not _show_page("pol"):
		return
	var pass_button := _find_button(_shell.get("sheet_host"), func(b: Button) -> bool:
		return not b.disabled and b.text == tr("UI_POLITICS_PASS"))
	if pass_button != null:
		pass_button.pressed.emit()
	else:
		print("playthrough_test: no reform Pass button was enabled this year; refusal path not exercised")


## Taps are sent through the map's own province_selected signal, which its tap handler emits.
func _tap_provinces() -> void:
	var map: Node = _shell.get("_map") as Node
	if map == null:
		_fail("the shell has no map to tap")
		return
	var tapped := 0
	for id in range(1, 1000):
		if tapped >= TAP_COUNT:
			break
		if str(map.call("sim_province_at", id)).is_empty():
			continue
		map.province_selected.emit(id)
		tapped += 1
	_expect(tapped == TAP_COUNT, "only %d provinces could be tapped" % tapped)


func _save_game() -> void:
	if not _show_page_menu():
		return
	if not _press_text(_shell.get("sheet_host"), tr("UI_SAVE")):
		return
	var save := _find_button(_shell.get("sheet_host"), func(b: Button) -> bool:
		return not b.disabled and b.text == "Save")
	_expect(save != null, "the save menu has no empty slot to save into")
	if save != null:
		save.pressed.emit()
	_expect(not (_host.call("ListSaves") as Array).is_empty(), "month 60 save wrote no save slot")


func _sweep_pages() -> void:
	for page: String in PAGE_TABLE.ORDER:
		if _show_page(page):
			_pages_opened[page] = int(_pages_opened.get(page, 0)) + 1
		_close_sheet()
		await _frames(1)


func _check_pages() -> void:
	for page: String in PAGE_TABLE.ORDER:
		var opened := int(_pages_opened.get(page, 0))
		_expect(opened >= 10, "page %s opened %d times, need 10" % [page, opened])


func _return_to_continue() -> void:
	_close_sheet()
	_save_shot(TARGET_MONTH)
	if not _show_page_menu() or not _press_text(_shell.get("sheet_host"), tr("UI_MAIN_MENU")):
		return
	var title: Node = null
	for _i in range(120):
		await process_frame
		if current_scene != _shell and current_scene != null and current_scene.find_child("NewGame", true, false) != null:
			title = current_scene
			break
	if title == null:
		_fail("main menu did not open the title screen")
		return
	var cont := title.find_child("Continue", true, false)
	if cont == null or not cont.visible:
		_fail("Continue is not shown after the main menu")
		return
	_press(title, "Continue")
	if not await _wait_for_shell():
		_fail("Continue did not reopen the shell")
		return
	_expect(_month() == TARGET_MONTH, "Continue restored month %d, not %d" % [_month(), TARGET_MONTH])


# --- helpers that press controls ---

func _answer_card(card: Node) -> void:
	var choice := _find_button(card, func(b: Button) -> bool: return b.toggle_mode and b.is_visible_in_tree())
	if choice == null:
		_fail("an event card has no option to choose")
		return
	choice.pressed.emit()
	var confirm := _find_button(card, func(b: Button) -> bool: return b.text == tr("EVENT_SEAL_DECREE"))
	if confirm == null or confirm.disabled:
		_fail("an event card could not be sealed")
		return
	confirm.pressed.emit()
	cards_answered += 1
	await _frames(1)
	if _open_card() != null:
		_fail("an event card stayed open after it was sealed")


func _open_card() -> Node:
	for child in _shell.get_children():
		if child.has_signal("choice_confirmed") and child.visible:
			return child
	return null


func _show_page(page: String) -> bool:
	_close_sheet()
	if page in PAGE_TABLE.MENU:
		return _show_page_menu() and _press_text(_shell.get("sheet_host"), tr(PAGE_TABLE.PAGES[page]["label"]))
	var group: String = PAGE_TABLE.group_of(page)
	if not _press(_shell, "Rail/" + group.capitalize()):
		return false
	if page == PAGE_TABLE.GROUPS[group][0]:
		return true
	return _press(_shell, "Tab_" + page)


func _show_page_menu() -> bool:
	_close_sheet()
	return _press(_shell, "TopRight/Menu")


func _close_sheet() -> void:
	var sheet := _shell.get_node_or_null("Sheet") as Control
	if sheet != null and sheet.visible:
		_press(_shell, "Sheet/Body/Header/Close")


func _press(node: Node, path: String) -> bool:
	var target: Node = node.get_node_or_null(path) if path.contains("/") else node.find_child(path, true, false)
	if not (target is BaseButton):
		_fail("missing control " + path)
		return false
	var button := target as BaseButton
	if button.disabled:
		_fail("control is disabled: " + path)
		return false
	button.pressed.emit()
	return true


func _press_text(node: Node, text: String) -> bool:
	var button := _find_button(node, func(b: Button) -> bool: return (b.text == text or b.text.begins_with(text + " (")) and b.is_visible_in_tree())
	if button == null or button.disabled:
		_fail("no enabled button reads '%s'" % text)
		return false
	button.pressed.emit()
	return true


func _find_button(node: Node, predicate: Callable) -> Button:
	for child in node.get_children():
		if child is Button and predicate.call(child):
			return child
		var found := _find_button(child, predicate)
		if found != null:
			return found
	return null


func _wait_for_shell() -> bool:
	for _i in range(120):
		await process_frame
		if current_scene != null and current_scene.has_method("clock_step_now"):
			_shell = current_scene
			return true
	return false


func _month() -> int:
	return int(_host.call("GetCampaignView").get("month", -1))


func _save_shot(month: int) -> void:
	if _shot_dir.is_empty():
		return
	var image := root.get_texture().get_image()
	if image != null:
		image.save_png(_shot_dir.path_join("month_%d.png" % month))


func _frames(count: int) -> void:
	for _i in range(count):
		await process_frame


func _expect(condition: bool, message: String) -> void:
	if not condition:
		_fail(message)


func _fail(message: String) -> void:
	failures.append(message)
	push_error("playthrough: " + message)


func _finish() -> void:
	for failure in failures:
		print("FAIL: " + failure)
	print("playthrough_test: %d failure(s), %d card(s) answered, %d yearly sweep(s), month %d" % [failures.size(), cards_answered, sweeps, _month()])
	quit(0 if failures.is_empty() else 1)
