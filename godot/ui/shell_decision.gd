extends RefCounted

## C5: the waiting decision: its card, the button that brings it back, and the refusal line.
## The shell owns this object and keeps the nodes, so tests and other parts still find them there.

const T = preload("res://ui/kit/tokens.gd")

var shell: Control


func _init(owner_shell: Control) -> void:
	shell = owner_shell


func _show_campaign_decision() -> void:
	_hide_choice_error()
	_set_decision_button(false)
	if not is_instance_valid(shell._event_card):
		shell._event_card = preload("res://ui/event_card.gd").new()
		shell.add_child(shell._event_card)
		shell._event_card.choice_confirmed.connect(_on_choice_confirmed)
		shell._event_card.set_aside.connect(_on_decision_set_aside)
	var was_showing: bool = shell._event_card.visible
	var decision: Variant = shell._campaign_view.get("decision")
	shell._event_card.show_decision(decision if decision is Dictionary else {})
	if not was_showing and shell._event_card.visible:
		shell.request_cue("bell")

func _on_choice_confirmed(option_id: String) -> void:
	shell.campaign_choice_requested.emit(option_id)
	var host := shell.get_node_or_null("/root/CampaignHost")
	if host == null:
		return
	var result: Dictionary = host.call("ChooseCard", option_id)
	if not bool(result.get("ok", false)):
		_show_choice_error()
		return
	_hide_choice_error()
	shell.request_cue("seal")
	if is_instance_valid(shell._event_card):
		shell._event_card.hide()
	shell._decision_set_aside = false
	_set_decision_button(false)
	var view: Dictionary = result.get("view", {})
	if not view.is_empty():
		shell.set_campaign_view(view)

func _on_decision_set_aside() -> void:
	if _has_pending_decision():
		shell._decision_set_aside = true
		_set_decision_button(true)

func _open_waiting_decision() -> void:
	shell._decision_set_aside = false
	_set_decision_button(false)
	if _has_pending_decision():
		_show_campaign_decision()

func _has_pending_decision() -> bool:
	var decision: Variant = shell._campaign_view.get("decision")
	return decision is Dictionary and not (decision as Dictionary).is_empty()

func _build_decision_button() -> void:
	shell._decision_button = Button.new()
	shell._decision_button.name = "DecisionWaiting"
	shell._decision_button.text = tr("PLAY3_DECISION_WAITING")
	shell._decision_button.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	shell._decision_button.theme_type_variation = "Primary"
	shell._decision_button.custom_minimum_size = Vector2(T.TOUCH, T.TOUCH)
	shell._decision_button.visible = false
	shell._decision_button.pressed.connect(_open_waiting_decision)
	shell.add_child(shell._decision_button)

func _set_decision_button(is_shown: bool) -> void:
	if is_instance_valid(shell._decision_button):
		shell._decision_button.visible = is_shown
		shell._layout()

func _show_choice_error() -> void:
	if not is_instance_valid(shell._choice_error):
		shell._choice_error = Label.new()
		shell._choice_error.name = "ChoiceUnavailable"
		shell._choice_error.text = tr("PLAY3_CHOICE_UNAVAILABLE")
		shell._choice_error.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		shell._choice_error.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		shell._choice_error.mouse_filter = Control.MOUSE_FILTER_IGNORE
		shell._choice_error.anchor_right = 1.0
		shell._choice_error.offset_left = 8
		shell._choice_error.offset_right = -8
		shell._choice_error.offset_top = 48
		shell._choice_error.offset_bottom = 80
		shell.add_child(shell._choice_error)
	shell._choice_error.visible = true

func _hide_choice_error() -> void:
	if is_instance_valid(shell._choice_error):
		shell._choice_error.visible = false
