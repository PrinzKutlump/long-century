extends HBoxContainer
## The nation chip's content: flag, date, money, monthly change and rank.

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
	var rank := PARTS.column(0)
	rank.name = "Rank"
	rank.size_flags_horizontal = Control.SIZE_SHRINK_END
	rank.alignment = BoxContainer.ALIGNMENT_CENTER
	add_child(rank)
	rank.add_child(PARTS.label("", "Muted", "RankCaption"))
	rank.add_child(PARTS.label("", "Small", "RankValue"))


func set_values(date: String, treasury: String, change: float, has_change: bool) -> void:
	($Info/DateValue as Label).text = date
	var money := $Info/Money
	(money.get_node("TreasuryValue") as Label).text = treasury
	var moved := money.get_node("Change") as Label
	moved.text = PARTS.signed_money(change) if has_change else ""
	moved.theme_type_variation = "Good" if change >= 0 else "Bad"


func set_rank(caption: String, value: String) -> void:
	($Rank/RankCaption as Label).text = caption
	($Rank/RankValue as Label).text = value
	$Rank.visible = not value.is_empty()
