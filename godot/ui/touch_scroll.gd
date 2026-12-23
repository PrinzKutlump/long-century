extends Node
## #2118: a button inside a ScrollContainer must pass finger drags up to the list.
## Godot's default (STOP) lets a button swallow the drag, so the list does not scroll
## and a slightly moving tap is lost. Every button under a scroll gets PASS, so a tap
## still presses it and a drag scrolls. Sliders and text fields keep their own input.

func _ready() -> void:
	get_tree().node_added.connect(_on_node_added)
	for button in get_tree().root.find_children("*", "BaseButton", true, false):
		_fix(button)

func _on_node_added(node: Node) -> void:
	if node is BaseButton:
		_fix(node)

func _fix(button: Node) -> void:
	if _inside_scroll(button):
		(button as Control).mouse_filter = Control.MOUSE_FILTER_PASS

func _inside_scroll(node: Node) -> bool:
	var parent := node.get_parent()
	while parent != null:
		if parent is ScrollContainer:
			return true
		parent = parent.get_parent()
	return false
