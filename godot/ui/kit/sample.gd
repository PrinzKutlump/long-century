extends Control
## Test builds only: every kit part on one page, to check on the phone. Its figures are made up.

const T = preload("res://ui/kit/tokens.gd")
const THEME = preload("res://ui/kit/theme.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const HEADER = preload("res://ui/kit/panel_header.gd")
const TABS = preload("res://ui/kit/tabs.gd")
const SLIDER = preload("res://ui/kit/slider.gd")
const MARKER = preload("res://ui/kit/map_marker.gd")
const CARD = preload("res://ui/kit/decision_card.gd")

var _slider: SLIDER
var _said: Label


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	var back := ColorRect.new()
	back.color = T.PANEL
	back.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(back)
	var scroll := ScrollContainer.new()
	scroll.name = "Scroll"
	scroll.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT, Control.PRESET_MODE_MINSIZE, 12)
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll.scroll_deadzone = T.TAP_SLOP
	add_child(scroll)
	var page := PARTS.column(T.GAP)
	scroll.add_child(page)
	var head := PARTS.row()
	page.add_child(head)
	var header := HEADER.new()
	header.title.text = "Night atlas parts"
	header.set_sub("Made-up figures, for checking the look and the touch")
	header.set_figure("+£7.2k", "a month", T.GOOD)
	head.add_child(header)
	var close := PARTS.button("Close", "", "SampleClose")
	close.pressed.connect(hide)
	head.add_child(close)
	var tabs := TABS.new()
	page.add_child(tabs)
	tabs.setup([["a", "Summary", "TabA"], ["b", "Taxes", "TabB"], ["c", "Spending", "TabC"], ["d", "Aims", "TabD"]], "a")
	tabs.selected.connect(func(id: String): _say("Tab " + id))
	var buttons := PARTS.row()
	page.add_child(buttons)
	var main := PARTS.button("Main button", "Primary", "Main")
	main.pressed.connect(_say.bind("Main button pressed"))
	buttons.add_child(main)
	var second := PARTS.button("Second button", "", "Second")
	second.pressed.connect(_say.bind("Second button pressed"))
	buttons.add_child(second)
	buttons.add_child(PARTS.button("Cannot yet", "", "Blocked", "A blocked button says why when tapped."))
	_said = PARTS.label("Tap, swipe and drag.", "Muted", "Said")
	page.add_child(_said)
	_slider = SLIDER.new("Sample")
	_slider.set_data("Schools", 60, "more can read", "−£3.1k")
	_slider.changed.connect(func(value: int):
		_slider.set_data("Schools", value, "more can read", "−£3.1k")
		_say("Slider set to %d%%" % value))
	page.add_child(_slider)
	var tiles := PARTS.row()
	page.add_child(tiles)
	tiles.add_child(PARTS.stat_tile("People", "People", "25.4M", "growing"))
	tiles.add_child(PARTS.stat_tile("Army", "Army", "120k", "12 brigades"))
	PARTS.set_tile(tiles.get_node("People"), "25.4M", "growing", [21.0, 22.0, 22.0, 23.5, 24.1, 25.4])
	PARTS.set_tile(tiles.get_node("Army"), "120k", "no history yet, no line")
	page.add_child(PARTS.bar(0.63, T.ACC, "Bar"))
	var markers := PARTS.row()
	page.add_child(markers)
	for marker: Control in [MARKER.new("army", "12k"), MARKER.new("price", "£4.5k")]:
		marker.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
		markers.add_child(marker)
	var card := CARD.new()
	card.name = "Decision"
	card.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	page.add_child(card)
	card.show_card("A famine in the west", "The harvest has failed. What shall the ministers do?", [
		{"id": "grain", "label": "Buy grain abroad", "effects": [["+ calm", true], ["− £12k", false]]},
		{"id": "wait", "label": "Wait for next year", "effects": [["− unrest rises", false]]},
	])
	card.chosen.connect(func(id: String): _say("Chose " + id))


func _say(text: String) -> void:
	_said.text = text
