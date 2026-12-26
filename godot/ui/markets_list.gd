extends VBoxContainer

## N27 (#2316): the Markets list, one card per priced good - its price, how it stands against the
## 1836 price (world.base) and whether the nation's need is met (nation.fill, 1 = all met).
## Short goods come first, least met first, and carry a Build button. A view without world.base
## (the old fixture) shows the prices without the 1836 part.

const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const ENGLISH = preload("res://ui/strings.en.translation")

signal build_requested(good: String)

## Under this share of the need met, the good is short and gets a Build button.
const SHORT_AT := 0.95

static var _translated := false


func setup(view: Dictionary) -> void:
	_translate()
	for child in get_children():
		remove_child(child)
		child.queue_free()
	var world: Variant = view.get("world", {})
	if not world is Dictionary or not (world as Dictionary).get("price") is Dictionary:
		return
	var prices: Dictionary = (world as Dictionary)["price"]
	var bases: Dictionary = {}
	if (world as Dictionary).get("base") is Dictionary:
		bases = (world as Dictionary)["base"]
	var fill: Dictionary = {}
	var nation: Variant = view.get("nation", {})
	if nation is Dictionary and (nation as Dictionary).get("fill") is Dictionary:
		fill = (nation as Dictionary)["fill"]
	var rows: Array[Dictionary] = []
	for good: String in prices:
		if prices[good] is float or prices[good] is int:
			rows.append(_row(good, float(prices[good]), bases, fill, rows.size()))
	rows.sort_custom(func(a: Dictionary, b: Dictionary) -> bool:
		if a.short != b.short:
			return a.short  # short goods first
		if a.short:
			return a.met < b.met  # the least met first
		if a.dearness != b.dearness:
			return a.dearness > b.dearness  # then the dearest against 1836
		return a.index < b.index)  # a stable order when nothing sets them apart
	for row in rows:
		add_child(_card(row))


func _row(good: String, price: float, bases: Dictionary, fill: Dictionary, index: int) -> Dictionary:
	var base := 0.0
	if bases.has(good) and (bases[good] is float or bases[good] is int):
		base = maxf(float(bases[good]), 0.0)
	var met := 1.0
	if fill.has(good) and (fill[good] is float or fill[good] is int):
		met = maxf(float(fill[good]), 0.0)
	var dearness := 0.0
	var change := 0
	if base > 0.0:
		dearness = price / base - 1.0
		change = roundi(dearness * 100.0)
	return {
		"good": good, "price": price, "base": base, "met": met, "index": index,
		"short": met < SHORT_AT, "dearness": dearness, "change": change,
	}


func _card(row: Dictionary) -> PanelContainer:
	var card := PARTS.card("Good_" + row.good)
	var box := PARTS.column(2)
	card.add_child(box)
	box.add_child(PARTS.label("%s · £%.2f" % [tr("GD20B_GOOD_" + row.good.to_upper()), row.price],
		"", "Name", true))
	box.add_child(PARTS.label(_note(row), "Muted", "Note", true))
	if row.base > 0.0:
		box.add_child(PARTS.bar(clampf(row.price / (2.0 * row.base), 0.0, 1.0), T.ACC, "Bar"))
		var vs := PARTS.label(_vs_1836(row), "", "Vs1836", true)
		vs.add_theme_color_override("font_color", _vs_color(int(row.change)))
		box.add_child(vs)
	if row.short:
		var build := PARTS.button(tr("GN_BUILD"), "", "Build_" + row.good)
		build.pressed.connect(func() -> void: build_requested.emit(row.good))
		box.add_child(build)
	return card


func _note(row: Dictionary) -> String:
	if row.short:
		return tr("N27_SHORT") % roundi(clampf(row.met, 0.0, 1.0) * 100.0)
	return tr("N27_ENOUGH")


## "+15% on 1836"; the kit writes minus signs with the true minus glyph.
func _vs_1836(row: Dictionary) -> String:
	return (tr("N27_VS_1836") % int(row.change)).replace("-", "−")


func _vs_color(change: int) -> Color:
	if change >= 5:
		return T.BAD  # dearer by 5% or more
	if change <= -5:
		return T.GOOD  # cheaper by 5% or more
	return T.MUT


func _translate() -> void:
	if not _translated:
		TranslationServer.add_translation(ENGLISH)
		_translated = true
