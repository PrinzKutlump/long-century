extends HBoxContainer
## The nation chip's content: flag, date, money, monthly change, people, army and rank.

const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")


func build() -> void:
	add_theme_constant_override("separation", T.GAP)
	var words := PARTS.column(0)
	words.name = "Info"
	words.alignment = BoxContainer.ALIGNMENT_CENTER
	add_child(words)
	words.add_child(PARTS.label("", "Muted", "DateValue"))
	var money := PARTS.row(6)
	money.name = "Money"
	words.add_child(money)
	var treasury := PARTS.label("", "Figure", "TreasuryValue")
	treasury.add_theme_font_size_override("font_size", 17)
	money.add_child(treasury)
	money.add_child(PARTS.label("", "Good", "Change"))
	for part: String in ["People", "Army", "Rank"]:
		var column := PARTS.column(0)
		column.name = part
		column.size_flags_horizontal = Control.SIZE_SHRINK_END
		column.alignment = BoxContainer.ALIGNMENT_CENTER
		column.visible = false
		add_child(column)
		column.add_child(PARTS.label("", "Muted", part + "Caption"))
		column.add_child(PARTS.label("", "Small", part + "Value"))
	words.size_flags_horizontal = Control.SIZE_EXPAND_FILL


func set_values(date: String, treasury: String, change: float, has_change: bool) -> void:
	($Info/DateValue as Label).text = date
	var money := $Info/Money
	(money.get_node("TreasuryValue") as Label).text = treasury
	var moved := money.get_node("Change") as Label
	moved.text = PARTS.signed_money(change) if has_change else ""
	moved.theme_type_variation = "Good" if change >= 0 else "Bad"


func set_rank(caption: String, value: String) -> void:
	_column("Rank", caption, value)


## Population and land brigades of the player's nation, from the published view.
func set_totals(view: Dictionary) -> void:
	var people := float(view.get("nation", {}).get("stat", {}).get("pop", 0))
	_column("People", tr("UI_PEOPLE"), PARTS.people(people) if people > 0 else "")
	var brigades := 0
	for unit: Dictionary in view.get("units", []):
		if unit.get("owner") == view.get("country") and not unit.get("naval", false):
			for count in (unit.get("kinds", {}) as Dictionary).values():
				brigades += int(count)
	_column("Army", tr("UI_ARMY"), str(brigades) if view.has("units") else "")


func _column(part: String, caption: String, value: String) -> void:
	var column := get_node(part)
	(column.get_node(part + "Caption") as Label).text = caption
	(column.get_node(part + "Value") as Label).text = value
	column.visible = not value.is_empty()
