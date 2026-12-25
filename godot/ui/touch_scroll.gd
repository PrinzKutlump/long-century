extends Node
## #2118: touch behaviour for every screen, applied to nodes as they enter the tree.
## Inside a ScrollContainer a control must pass finger drags up to the list: Godot's
## default (STOP) lets it swallow the drag, so only the thin scrollbar scrolls.
## A tap on a greyed-out button shows its reason, which touch screens cannot hover for.

const REASON_SECONDS := 3.0
const TAP_SLOP := 16.0

var _press_at := Vector2.INF
var _layer: CanvasLayer
var _reason: Label

func _ready() -> void:
	get_tree().node_added.connect(_on_node_added)

func _on_node_added(node: Node) -> void:
	if not node is Control:
		return
	var control := node as Control
	if control is ScrollContainer:
		# A real finger always moves a few pixels. With Godot's default deadzone of 0 that counts
		# as a scroll and cancels the button under it, so the tap does nothing.
		_set_deadzone.call_deferred(control)
	if control is BaseButton:
		# A pinned header is moved between parents, so a button can enter the tree twice.
		if not control.gui_input.is_connected(_on_button_input):
			control.gui_input.connect(_on_button_input.bind(control))
	if not _inside_scroll(control):
		return
	# Sliders and text fields keep their own input (the budget slider scrolls by itself).
	if control is LineEdit or control is TextEdit or (control is Range and not control is ProgressBar):
		return
	if control.mouse_filter == Control.MOUSE_FILTER_STOP:
		control.mouse_filter = Control.MOUSE_FILTER_PASS
	# A list that opens on press would open under a finger that only meant to scroll.
	if control is OptionButton or control is MenuButton:
		(control as BaseButton).action_mode = BaseButton.ACTION_MODE_BUTTON_RELEASE

## Untyped: the list can be freed before this deferred call runs.
func _set_deadzone(list: Variant) -> void:
	if is_instance_valid(list):
		list.scroll_deadzone = maxi(list.scroll_deadzone, int(TAP_SLOP))

func _inside_scroll(node: Node) -> bool:
	var parent := node.get_parent()
	while parent != null:
		if parent is ScrollContainer:
			return true
		parent = parent.get_parent()
	return false

func _on_button_input(event: InputEvent, button: BaseButton) -> void:
	if not event is InputEventMouseButton or event.button_index != MOUSE_BUTTON_LEFT:
		return
	if event.pressed:
		_press_at = event.global_position
	elif button.disabled and not button.tooltip_text.is_empty() \
			and event.global_position.distance_to(_press_at) <= TAP_SLOP:
		show_reason(button.tooltip_text)

func show_reason(text: String) -> void:
	if _layer == null:
		_layer = CanvasLayer.new()
		_layer.layer = 100
		add_child(_layer)
		var panel := PanelContainer.new()
		panel.name = "Reason"
		panel.mouse_filter = Control.MOUSE_FILTER_IGNORE
		panel.set_anchors_and_offsets_preset(Control.PRESET_TOP_WIDE)
		panel.offset_left = 80.0
		panel.offset_right = -80.0
		panel.offset_top = 52.0
		panel.theme = load("res://ui/kit/theme.gd").build()
		_layer.add_child(panel)
		_reason = Label.new()
		_reason.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		_reason.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		_reason.mouse_filter = Control.MOUSE_FILTER_IGNORE
		panel.add_child(_reason)
	_reason.text = text
	_reason.get_parent().visible = true
	get_tree().create_timer(REASON_SECONDS).timeout.connect(_hide_reason.bind(text))

func _hide_reason(text: String) -> void:
	if _reason != null and _reason.text == text:
		_reason.get_parent().visible = false
