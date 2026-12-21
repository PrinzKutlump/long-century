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
var _errors: PackedStringArray = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	_check_prompt()
	_check_record_close()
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
