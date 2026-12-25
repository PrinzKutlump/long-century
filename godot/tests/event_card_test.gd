extends SceneTree

## CLK3a (#1459): a pending decision card is shown and the campaign waits for the player.

const CARD = preload("res://ui/event_card.gd")
const SHELL = preload("res://ui/shell.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
const LIVE_DECISION := {
	"title": "The Government of India",
	"month": 274,
	"txt": "London is reviewing the institutions through which it governs India.",
	"history": "The Government of India Act transferred governing powers to the Crown.",
	"opts": [
		{"k": "fund", "label": "Fund a civilian administration", "txt": "Spend one month of national revenue."},
		{"k": "hold", "label": "Keep the existing arrangements", "txt": "Save the money."},
	],
}
const CHECK := "\u2713 "
const JITTER := Vector2(2, 4)
var _errors: PackedStringArray = []


func _initialize() -> void:
	create_timer(120.0).timeout.connect(func() -> void:
		printerr("event_card_test: timed out")
		quit(1))
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	Input.set_emulate_touch_from_mouse(true)
	_check_prompt()
	_check_record_close()
	await _check_scroll_and_marks()
	await _check_touch_choice()
	for dimensions: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		for text_scale: float in [1.0, 1.25]:
			await _check_layout(dimensions, text_scale)
	for message in _errors:
		push_error(message)
	print("event_card_test: %d failure(s)" % _errors.size())
	quit(0 if _errors.is_empty() else 1)


func _check_prompt() -> void:
	var card := CARD.new()
	root.add_child(card)
	card.show_decision(LIVE_DECISION)
	_expect(card.visible, "Decision card is not visible")
	var heading := card.find_child("Heading", true, false) as Label
	_expect(heading != null and heading.text == LIVE_DECISION["title"], "Card title differs")
	var prompt := card.find_child("PausedPrompt", true, false) as Label
	_expect(prompt != null, "Paused prompt is missing")
	_expect(prompt != null and prompt.text == tr("EVENT_PAUSED_PROMPT"), "Paused prompt text differs")
	var picked: Array[String] = []
	var aside: Array[bool] = []
	card.choice_confirmed.connect(func(id: String): picked.append(id))
	card.set_aside.connect(func(): aside.append(true))
	var buttons := card.find_children("*", "Button", true, false)
	_expect(buttons.size() == 4, "Decision card must show two choices, confirm and set aside")
	var confirm := buttons[2] as Button
	_expect(confirm.disabled, "Confirm is enabled before a choice")
	_expect(confirm.text == tr("EVENT_CHOOSE_OPTION"), "Confirm caption differs before choosing")
	buttons[1].pressed.emit()
	_expect(not confirm.disabled, "Confirm stays disabled after choosing")
	_expect(confirm.text == tr("EVENT_SEAL_DECREE"), "Confirm caption differs after choosing")
	_expect(picked.is_empty(), "Choosing alone confirmed without the player's seal")
	_expect(card.visible, "The card closed before confirmation; the game did not wait")
	confirm.pressed.emit()
	_expect(picked == ["hold"], "Confirm did not forward the chosen option")
	buttons[3].pressed.emit()
	_expect(aside.size() == 1 and not card.visible, "Laying the card aside did not close it")
	card.free()


func _check_record_close() -> void:
	var card := CARD.new()
	root.add_child(card)
	card.show_event_record({"id": "x", "txt": "Body"})
	var buttons := card.find_children("*", "Button", true, false)
	_expect(buttons.size() == 1 and buttons[0].text == tr("EVENT_CLOSE"), "Event record close caption differs")
	card.free()


func _check_scroll_and_marks() -> void:
	var viewport := SubViewport.new()
	viewport.size = Vector2i(915, 412)
	root.add_child(viewport)
	var host := SHELL.instantiate()
	host.map_scene = null
	viewport.add_child(host)
	var card := CARD.new()
	host.add_child(card)
	var first := _long_decision("A long first question", 4)
	card.show_decision(first)
	await _frames(3)
	var scroll := _scroll(card)
	_expect(scroll.scroll_vertical == 0, "The first card did not open at its title")
	var options := _option_buttons(card)
	_check_marks(options, -1, "A new card")
	options[1].pressed.emit()
	await _frames(3)
	_expect(scroll.scroll_vertical > 0, "Choosing an option did not scroll the first card")
	_check_marks(options, 1, "The first choice")
	options[2].pressed.emit()
	await _frames(3)
	_check_marks(options, 2, "Moving the choice")
	var scrolled := scroll.scroll_vertical
	card.show_decision(first)
	await _frames(3)
	_expect(scroll.scroll_vertical == scrolled, "Showing the same decision again changed the scroll")
	_check_marks(options, 2, "The same decision shown again")
	var second := _long_decision("A long second question", 5)
	card.show_decision(second)
	await _frames(3)
	var heading := card.find_child("Heading", true, false) as Label
	_expect(heading != null and heading.text == second["title"], "The second card title differs")
	_expect(scroll.scroll_vertical == 0, "The second card opened scrolled down")
	_expect(heading != null and scroll.get_global_rect().grow(1.0).encloses(heading.get_global_rect()),
		"The second card title is outside the visible scroll area")
	_check_marks(_option_buttons(card), -1, "The new second card")
	_option_buttons(card)[1].pressed.emit()
	await _frames(3)
	_expect(scroll.scroll_vertical > 0, "The second card did not scroll after a choice")
	card.show_event_record({
		"id": "long_record",
		"title": "A long event record",
		"txt": "The record body is long enough to need scrolling on a phone. ".repeat(12),
		"history": "The history is long enough to need scrolling on a phone. ".repeat(12),
	})
	await _frames(3)
	var record_heading := card.find_child("Heading", true, false) as Label
	_expect(scroll.scroll_vertical == 0, "An event record opened scrolled down")
	_expect(record_heading != null and record_heading.text == "A long event record", "Event record title differs")
	_expect(record_heading != null and scroll.get_global_rect().grow(1.0).encloses(record_heading.get_global_rect()),
		"Event record title is outside the visible scroll area")
	viewport.free()


func _check_touch_choice() -> void:
	root.size = Vector2i(915, 412)
	root.content_scale_size = Vector2i(915, 412)
	var host := SHELL.instantiate()
	host.map_scene = null
	root.add_child(host)
	current_scene = host
	var card := CARD.new()
	host.add_child(card)
	card.show_decision(LIVE_DECISION)
	await _frames(3)
	var picked: Array[String] = []
	card.choice_confirmed.connect(func(id: String): picked.append(id))
	var options := _option_buttons(card)
	_expect(options.size() == 2, "The touch card must show two choices")
	if options.size() != 2:
		host.free()
		return
	await _tap(options[1])
	_check_marks(options, 1, "The tapped second answer")
	_expect(picked.is_empty(), "Tapping an answer alone confirmed the choice")
	var seals := card.find_children("*", "Button", true, false).filter(
		func(button: Button) -> bool: return button.text == tr("EVENT_SEAL_DECREE"))
	_expect(seals.size() == 1, "The seal button did not appear after the touch")
	if seals.size() == 1:
		await _tap(seals[0])
	_expect(picked == [LIVE_DECISION["opts"][1]["k"]], "The seal button did not send the tapped answer")
	current_scene = null
	host.free()


func _long_decision(title: String, option_count: int) -> Dictionary:
	var options: Array[Dictionary] = []
	for index in option_count:
		options.append({
			"k": "opt%d" % index,
			"label": "Choice number %d for the long card" % (index + 1),
			"txt": "What this choice does is explained here in a full sentence.",
		})
	return {
		"title": title,
		"month": 274,
		"txt": "The situation paragraph is long enough to take several lines on a phone. ".repeat(5),
		"history": "The historical record is also long enough to take several lines. ".repeat(5),
		"opts": options,
	}


func _scroll(card: Control) -> ScrollContainer:
	return card.find_children("*", "ScrollContainer", true, false)[0] as ScrollContainer


func _option_buttons(card: Control) -> Array:
	return card.find_children("*", "Button", true, false).filter(
		func(button: Button) -> bool: return button.has_meta("label"))


func _check_marks(options: Array, chosen: int, context: String) -> void:
	var marked := 0
	for index in options.size():
		var button := options[index] as Button
		var label: String = button.get_meta("label")
		var is_marked := button.text.begins_with(CHECK)
		if is_marked:
			marked += 1
		var expected := index == chosen
		_expect(is_marked == expected, "%s: option %d mark differs: %s" % [context, index, button.text])
		_expect(button.text == (CHECK if expected else "") + label,
			"%s: option %d text differs: %s" % [context, index, button.text])
		_expect(button.theme_type_variation == ("Primary" if expected else ""),
			"%s: option %d style differs: %s" % [context, index, button.theme_type_variation])
	_expect(marked == (0 if chosen < 0 else 1), "%s: expected one marked option, got %d" % [context, marked])


func _tap(button: Button) -> void:
	_expect(button != null and button.is_visible_in_tree(), "nothing to tap")
	if button == null:
		return
	var at := root.get_final_transform() * button.get_global_rect().get_center()
	await _touch(at, true)
	var drag := InputEventScreenDrag.new()
	drag.position = at + JITTER
	drag.relative = JITTER
	Input.parse_input_event(drag)
	await _frames(1)
	await _touch(at + JITTER, false)


func _touch(at: Vector2, pressed: bool) -> void:
	var event := InputEventScreenTouch.new()
	event.position = at
	event.pressed = pressed
	Input.parse_input_event(event)
	await _frames(3)


func _frames(count: int) -> void:
	for frame in count:
		await process_frame


func _check_layout(dimensions: Vector2i, text_scale: float) -> void:
	var viewport := SubViewport.new()
	viewport.size = dimensions
	root.add_child(viewport)
	var host := SHELL.instantiate()
	host.map_scene = null
	host.theme = host.theme.duplicate()
	host.theme.default_font_size = roundi(host.theme.default_font_size * text_scale)
	viewport.add_child(host)
	var card := CARD.new()
	host.add_child(card)
	card.show_decision(LIVE_DECISION)
	await process_frame
	await process_frame
	var bounds := Rect2(Vector2.ZERO, Vector2(dimensions))
	var panel := card.get_child(0) as PanelContainer
	_expect(card.visible and bounds.encloses(panel.get_global_rect()), "Decision card overflows the viewport")
	_expect(panel.mouse_filter == Control.MOUSE_FILTER_STOP, "Decision card does not block input behind it")
	_expect(card.find_child("PausedPrompt", true, false) != null, "Paused prompt missing in layout")
	for button: Button in card.find_children("*", "Button", true, false):
		_expect(button.size.y >= 44 and button.size.x <= panel.size.x, "Decision button target does not fit")
	viewport.free()


func _expect(condition: bool, message: String) -> void:
	if not condition:
		_errors.append(message)
