extends RefCounted
# UI5a (#1499, B388): colour-blind owner-colour palettes. Pure data and static functions.
# Each palette has eight owner slots; no nodes, selection setting or shader wiring here.

const NAMES := ["normal", "red_green", "blue_yellow"]
static var current := "normal"
const NORMAL := [
	Color("#1f77b4"), Color("#d62728"), Color("#2ca02c"), Color("#ff7f0e"),
	Color("#9467bd"), Color("#8c564b"), Color("#e377c2"), Color("#17becf"),
]
const RED_GREEN := [
	Color("#E69F00"), Color("#56B4E9"), Color("#009E73"), Color("#F0E442"),
	Color("#0072B2"), Color("#D55E00"), Color("#CC79A7"), Color("#999999"),
]
const BLUE_YELLOW := [
	Color("#D55E00"), Color("#009E73"), Color("#CC79A7"), Color("#5A2A82"),
	Color("#7A0403"), Color("#2F4F4F"), Color("#E69F00"), Color("#999999"),
]


## Returns a copy of the three palette names in display order.
static func names() -> Array:
	return NAMES.duplicate()


## Selects a palette by name; unknown names return false and leave current unchanged.
static func set_current(palette_name: String) -> bool:
	if not NAMES.has(palette_name):
		return false
	current = palette_name
	return true


## Returns the eight owner colours for name; an unknown name uses the normal palette.
static func colors(name: String) -> Array[Color]:
	var source: Array = NORMAL
	if name == "red_green":
		source = RED_GREEN
	elif name == "blue_yellow":
		source = BLUE_YELLOW
	var result: Array[Color] = []
	result.assign(source)
	return result


## Returns the colour at index in palette name, wrapping around all eight slots.
static func color_at(name: String, index: int) -> Color:
	return colors(name)[posmod(index, 8)]
