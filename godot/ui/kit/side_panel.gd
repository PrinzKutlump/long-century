extends PanelContainer
## The one right-hand panel: header and 48 close button, pinned tabs, then content that scrolls by finger.
## Set it up in shell.tscn: Body/Header/{Slot,Close}, Body/Tabs, Body/Scroll/SheetHost.

signal close_requested

const T = preload("res://ui/kit/tokens.gd")
const HEADER = preload("res://ui/kit/panel_header.gd")
const TABS = preload("res://ui/kit/tabs.gd")
const ICON = preload("res://ui/kit/icon.gd")

var header: HEADER
var _slide: Tween


func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_STOP
	($Body/Scroll as ScrollContainer).scroll_deadzone = T.TAP_SLOP
	var close := $Body/Header/Close as Button
	close.custom_minimum_size = Vector2(T.TOUCH, T.TOUCH)
	ICON.on(close, "close")
	close.pressed.connect(func(): close_requested.emit())
	header = HEADER.new()
	$Body/Header/Slot.add_child(header)


## Drops any pinned page header and tabs, and shows the plain title.
func reset(title: String) -> void:
	for slot: Node in [$Body/Header/Slot, $Body/Tabs]:
		for child in slot.get_children():
			if child != header:
				slot.remove_child(child)
				child.queue_free()
	header.visible = true
	header.title.text = title
	($Body/Scroll as ScrollContainer).scroll_vertical = 0


## A page's own header and tabs stay in place while its content scrolls.
func pin(page: Control) -> void:
	var own_header: Variant = page.get("pinned_header")
	if own_header is Control:
		header.visible = false
		(own_header as Control).reparent($Body/Header/Slot, false)
	var own_tabs: Variant = page.get("pinned_tabs")
	if own_tabs is Control:
		(own_tabs as Control).reparent($Body/Tabs, false)


## Tabs for a rail item that holds several pages.
func add_tabs(items: Array, current: String) -> Control:
	var tabs: Control = TABS.new()
	tabs.name = "GroupTabs"
	$Body/Tabs.add_child(tabs)
	tabs.setup(items, current)
	return tabs


## Slides in from the right. The panel must already be placed at `at`.
func slide_in(at: Vector2) -> void:
	if _slide != null:
		_slide.kill()
	position = at + Vector2(size.x + T.EDGE, 0)
	_slide = create_tween()
	_slide.tween_property(self, "position", at, T.SLIDE_SECONDS).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)


func settle(at: Vector2) -> void:
	if _slide != null and _slide.is_running():
		_slide.kill()
	position = at
