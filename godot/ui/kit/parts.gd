extends RefCounted
## Small Night atlas parts as factories: label, button, card, stat tile, bar, effect chip.

const T = preload("res://ui/kit/tokens.gd")
const BAR = preload("res://ui/kit/bar.gd")
const SPARK = preload("res://ui/kit/spark.gd")


static func label(text: String, variation: String = "", node_name: String = "", wrap: bool = false) -> Label:
	var out := Label.new()
	if not node_name.is_empty():
		out.name = node_name
	out.text = text
	out.theme_type_variation = variation
	if wrap:
		out.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		out.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	out.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return out


## variant: "" secondary, "Primary" main. A disabled button with a reason says it on tap (TouchScroll).
## A head count given in thousands, in short form: 34.1M, 850k.
static func people(thousands: float) -> String:
	if thousands >= 1_000_000:
		return "%.2fbn" % (thousands / 1_000_000.0)
	if thousands >= 10_000:
		return "%.0fM" % (thousands / 1_000.0)
	if thousands >= 1_000:
		return "%.1fM" % (thousands / 1_000.0)
	return "%dk" % floori(thousands + 0.5)


static func button(text: String, variant: String = "", node_name: String = "", reason: String = "") -> Button:
	var out := Button.new()
	if not node_name.is_empty():
		out.name = node_name
	out.text = text
	out.theme_type_variation = variant
	out.custom_minimum_size = Vector2(T.TOUCH, T.TOUCH)
	out.disabled = not reason.is_empty()
	out.tooltip_text = reason
	return out


static func card(node_name: String = "") -> PanelContainer:
	var out := PanelContainer.new()
	if not node_name.is_empty():
		out.name = node_name
	out.theme_type_variation = "Card"
	out.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return out


static func column(separation: int = 2) -> VBoxContainer:
	var out := VBoxContainer.new()
	out.add_theme_constant_override("separation", separation)
	out.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return out


static func row(separation: int = T.GAP) -> HBoxContainer:
	var out := HBoxContainer.new()
	out.add_theme_constant_override("separation", separation)
	out.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return out


## Label, big figure, trend line and one short note, in a sunken well. "Name", "Figure", "Trend" and
## "Note" are inside it.
static func stat_tile(node_name: String, title: String, figure: String, note: String = "") -> PanelContainer:
	var tile := card(node_name)
	tile.theme_type_variation = "Well"
	var box := column(0)
	tile.add_child(box)
	box.add_child(label(title, "Muted", "Name"))
	var value := label(figure, "Figure", "Figure", true)
	box.add_child(value)
	box.add_child(SPARK.new())
	var line := label(note, "Muted", "Note", true)
	line.visible = not note.is_empty()
	box.add_child(line)
	return tile


static func set_tile(tile: Control, figure: String, note: String = "", trend: Array = []) -> void:
	tile.find_child("Trend", true, false).set("values", trend)
	(tile.find_child("Figure", true, false) as Label).text = figure
	var line := tile.find_child("Note", true, false) as Label
	line.text = note
	line.visible = not note.is_empty()


static func bar(share: float, color: Color = T.ACC, node_name: String = "") -> Control:
	var out: Control = BAR.new()
	if not node_name.is_empty():
		out.name = node_name
	out.color = color
	out.share = share
	return out


## A small effect chip under a choice: gains green with +, losses red with −.
static func chip(text: String, good: bool) -> PanelContainer:
	var out := card()
	out.theme_type_variation = "Well"
	out.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	out.add_child(label(text, "Good" if good else "Bad"))
	return out


## £ figures as the old game writes them: £783, £1.7k, £337k, £2.1M.
static func money(value: float) -> String:
	var amount := absf(value)
	var prefix := ("−" if value < 0 else "") + "£"
	if amount >= 10_000_000:
		return prefix + ("%.0fM" % (amount / 1_000_000.0))
	if amount >= 1_000_000:
		return prefix + ("%.1fM" % (amount / 1_000_000.0))
	if amount >= 10_000:
		return prefix + ("%dk" % floori(amount / 1_000.0 + 0.5))
	if amount >= 1_000:
		return prefix + ("%.1fk" % (amount / 1_000.0))
	return prefix + str(floori(amount + 0.5))


static func signed_money(value: float) -> String:
	return ("+" if value >= 0.5 else "") + money(value)
