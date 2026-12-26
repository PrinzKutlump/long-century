extends VBoxContainer
## NEWS2 (#2015), Night atlas round 8 pick B: the News page. "This month" is a printed front page,
## "Letters" holds what waits for your answer, "Your story" is your own record. Every line comes
## from the campaign view (CampaignNewsView); nothing is made up here.

signal decision_requested

const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const TABS = preload("res://ui/kit/tabs.gd")
const HEADER = preload("res://ui/kit/panel_header.gd")
const ICON = preload("res://ui/kit/icon.gd")
const PRINT_BOLD := "res://art/fonts/libre-caslon-text-700.woff2"
const PRINT_BODY := "res://art/fonts/libre-caslon-text-400.woff2"
const PAPER := Color("ecdfc4")
const PRINT := Color("241a0e")
const DOTS := {"war": T.BAD, "economy": T.GOOD, "choice": T.ACC, "diplomacy": T.MUT}

var pinned_header: HBoxContainer
var pinned_tabs: PanelContainer
var _view: Dictionary
var _tab := "paper"
var _filter := "all"
var _header: HEADER
var _body: VBoxContainer
var _paper: PanelContainer
var _drawn := ""


func _init() -> void:
	name = "NewsPage"
	add_theme_constant_override("separation", T.GAP)
	size_flags_horizontal = Control.SIZE_EXPAND_FILL
	pinned_header = PARTS.row()
	pinned_header.name = "NewsHeader"
	var mark := Control.new()
	mark.custom_minimum_size = Vector2(22, 26)
	mark.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	mark.draw.connect(_draw_mark.bind(mark))
	pinned_header.add_child(mark)
	_header = HEADER.new()
	pinned_header.add_child(_header)
	add_child(pinned_header)
	pinned_tabs = TABS.new()
	pinned_tabs.name = "NewsTabs"
	pinned_tabs.selected.connect(_on_tab)
	add_child(pinned_tabs)
	_body = PARTS.column(T.GAP)
	_body.name = "NewsBody"
	add_child(_body)


func _ready() -> void:
	var scroll := _scroll()
	if scroll != null:
		scroll.resized.connect(_fit_paper)
	_header.title.text = tr("GN_NEWS")
	_redraw()


func set_campaign_view(view: Dictionary) -> void:
	_view = view
	if is_node_ready():
		_redraw()


func _on_tab(id: String) -> void:
	_tab = id
	var scroll := _scroll()
	if scroll != null:
		scroll.scroll_vertical = 0
	_redraw()


func _scroll() -> ScrollContainer:
	var node := get_parent()
	while node != null and not node is ScrollContainer:
		node = node.get_parent()
	return node as ScrollContainer


## Rebuilds only when what this page shows has changed, so a button is not swapped under a finger.
func _redraw() -> void:
	var decision := _decision()
	var shown := JSON.stringify([_tab, _filter, _view.get("month"), _view.get("paper"), _view.get("story"), decision])
	if shown == _drawn:
		return
	_drawn = shown
	_header.set_sub(_date(int(_view.get("month", 0))))
	var letters := tr("NEWS_TAB_LETTERS")
	if not decision.is_empty():
		letters = "%s (1)" % letters
	pinned_tabs.setup([["paper", tr("NEWS_TAB_MONTH"), "TabPaper"], ["letters", letters, "TabLetters"],
		["story", tr("NEWS_TAB_STORY"), "TabStory"]], _tab)
	for child in _body.get_children():
		_body.remove_child(child)
		child.queue_free()
	_paper = null
	match _tab:
		"paper":
			_show_paper()
		"letters":
			_show_letters(decision)
		"story":
			_show_story()


func _decision() -> Dictionary:
	var decision: Variant = _view.get("decision")
	return decision if decision is Dictionary else {}


# --- This month -------------------------------------------------------------

func _show_paper() -> void:
	var paper: Variant = _view.get("paper")
	if not paper is Dictionary:
		_body.add_child(PARTS.label(tr("GN_NEWS_UNAVAILABLE"), "Muted", "NoNews", true))
		return
	_paper = PanelContainer.new()
	_paper.name = "Paper"
	var sheet := StyleBoxFlat.new()
	sheet.bg_color = PAPER
	sheet.set_corner_radius_all(T.RADIUS)
	sheet.set_content_margin_all(12)
	_paper.add_theme_stylebox_override("panel", sheet)
	_body.add_child(_paper)
	var page := PARTS.column(5)
	_paper.add_child(page)
	var masthead := _print(tr("NEWS_MASTHEAD") % str(paper["masthead"]), T.TITLE_FONT, 16, "Masthead")
	masthead.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	page.add_child(masthead)
	var issue := _print("%s · %s" % [paper["nation"], _date(int(paper["month"]))], PRINT_BODY, 12, "Issue")
	issue.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	page.add_child(issue)
	page.add_child(_rule(2))
	page.add_child(_rule(1))
	var stories: Array = paper.get("stories", [])
	var lead: Array = [tr("NEWS_QUIET"), tr("NEWS_QUIET_BODY")]
	if not stories.is_empty():
		lead = _split(str(stories[0]["text"]))
		var enemies: Array = paper.get("enemies", [])
		if str(stories[0]["category"]) == "war" and not enemies.is_empty():
			lead[1] = ("%s %s" % [lead[1], tr("NEWS_AT_WAR") % ", ".join(PackedStringArray(enemies))]).strip_edges()
	page.add_child(_print(str(lead[0]).to_upper(), PRINT_BOLD, 17, "Headline"))
	if not str(lead[1]).is_empty():
		page.add_child(_print(str(lead[1]), PRINT_BODY, 13, "LeadBody"))
	page.add_child(_rule(1))
	var columns := PARTS.row(8)
	columns.name = "Columns"
	page.add_child(columns)
	if stories.size() > 1:
		columns.add_child(_column(stories[1], "Second"))
		columns.add_child(_column_rule())
	elif stories.is_empty():
		var last := _last_heard()
		if not last.is_empty():
			var date := tr("NEWS_LAST_HEARD") % _date(int(last["month"]))
			columns.add_child(_article(date, str(last["text"]), "LastHeard"))
			columns.add_child(_column_rule())
	columns.add_child(_article(tr("NEWS_MARKETS"), _market(paper.get("market")), "Markets"))
	if stories.size() > 2:
		page.add_child(_rule(1))
		page.add_child(_column(stories[2], "Third"))
	_fit_paper.call_deferred()


func _column_rule() -> ColorRect:
	var line := _rule(0)
	line.custom_minimum_size.x = 1
	return line


## The newest report before this issue, so a quiet month still says what was last heard.
func _last_heard() -> Dictionary:
	for report: Dictionary in _view.get("reports", []):
		if not str(report["text"]).begins_with("A decision awaits:"):
			return report
	return {}


## The sheet of paper reaches the foot of the panel even in a quiet month.
func _fit_paper() -> void:
	var scroll := _scroll()
	if is_instance_valid(_paper) and scroll != null:
		_paper.custom_minimum_size.y = scroll.size.y


func _column(story: Dictionary, node_name: String) -> VBoxContainer:
	var key := "NEWS_CAT_" + str(story["category"]).to_upper()
	return _article(tr(key), str(story["text"]), node_name)


func _article(heading: String, text: String, node_name: String) -> VBoxContainer:
	var box := PARTS.column(0)
	box.name = node_name
	box.add_child(_print(heading, PRINT_BOLD, 13, "Heading"))
	box.add_child(_print(text, PRINT_BODY, 12, "Text"))
	return box


## A record of two sentences reads as a headline and a line under it.
func _split(text: String) -> Array:
	for mark: String in [". ", "; ", " ("]:
		var at := text.find(mark)
		if at > 14:
			var rest := text.substr(at + mark.length()).trim_suffix(".").trim_suffix(")").strip_edges()
			if rest.is_empty():
				break
			return [text.left(at), rest.left(1).to_upper() + rest.substr(1) + "."]
	return [text.trim_suffix("."), ""]


func _market(market: Variant) -> String:
	if not market is Dictionary:
		return tr("NEWS_PRICES_STEADY")
	var percent := int(market["percent"])
	var key := "NEWS_DEARER" if percent > 0 else "NEWS_CHEAPER"
	var since := tr("NEWS_SINCE_MONTH" if str(market["since"]) == "month" else "NEWS_SINCE_START")
	return tr(key) % [str(market["good"]).to_lower(), absi(percent), since]


func _print(text: String, font: String, size: int, node_name: String) -> Label:
	var label := PARTS.label(text, "", node_name, true)
	label.add_theme_font_override("font", load(font))
	label.add_theme_font_size_override("font_size", size)
	label.add_theme_color_override("font_color", PRINT)
	label.add_theme_constant_override("line_spacing", 0)
	return label


func _rule(height: int) -> ColorRect:
	var rule := ColorRect.new()
	rule.color = PRINT
	rule.custom_minimum_size.y = height
	rule.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return rule


# --- Letters and Your story -------------------------------------------------

func _show_letters(decision: Dictionary) -> void:
	if decision.is_empty():
		_body.add_child(PARTS.label(tr("NEWS_NO_LETTERS"), "Muted", "NoLetters", true))
	else:
		_body.add_child(PARTS.label(tr("NEWS_WAITING"), "Muted", "Waiting"))
		var card := PARTS.card("Letter")
		card.theme_type_variation = "Well"
		_body.add_child(card)
		var box := PARTS.column(4)
		card.add_child(box)
		box.add_child(PARTS.label(str(decision.get("title", "")), "Small", "LetterTitle", true))
		var month := int(decision.get("month", _view.get("month", 0)))
		box.add_child(PARTS.label("%s · %s" % [_date(month), tr("NEWS_GAME_WAITS")], "Muted", "LetterDate", true))
		box.add_child(PARTS.label(str(decision.get("txt", "")), "Muted", "LetterText", true))
		var answer := PARTS.button(tr("NEWS_ANSWER"), "Primary", "Answer")
		answer.pressed.connect(func(): decision_requested.emit())
		box.add_child(answer)
	var answered := _rows().filter(func(row: Dictionary): return row["category"] == "choice")
	if not answered.is_empty():
		_body.add_child(PARTS.label(tr("NEWS_EARLIER"), "Muted", "Earlier"))
		for row: Dictionary in answered.slice(0, 30):
			_body.add_child(_entry(row))


func _show_story() -> void:
	var filters := GridContainer.new()
	filters.name = "Filters"
	filters.columns = 4
	filters.add_theme_constant_override("h_separation", 4)
	_body.add_child(filters)
	for pair: Array in [["all", "NEWS_FILTER_ALL"], ["war", "NEWS_FILTER_WAR"],
			["world", "NEWS_FILTER_WORLD"], ["works", "NEWS_FILTER_WORKS"]]:
		var id: String = pair[0]
		var button := PARTS.button(tr(pair[1]), "Primary" if _filter == id else "", "Filter_" + id)
		button.custom_minimum_size.y = 48
		button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		button.pressed.connect(_on_filter.bind(id))
		filters.add_child(button)
	for button: Button in filters.get_children():
		for state: String in ["normal", "hover", "pressed", "hover_pressed"]:
			var style := button.get_theme_stylebox(state).duplicate() as StyleBox
			style.content_margin_left = 2
			style.content_margin_right = 2
			button.add_theme_stylebox_override(state, style)
	var rows := _rows()
	var shown := _filtered_rows(rows)
	if shown.is_empty():
		var no_match := _filter != "all" or not rows.is_empty()
		_body.add_child(PARTS.label(tr("NEWS_NO_MATCH" if no_match else "NEWS_NO_STORY"), "Muted",
			"NoMatch" if no_match else "NoStory", true))
	for row: Dictionary in shown.slice(0, 60):
		_body.add_child(_entry(row))


func _on_filter(id: String) -> void:
	_filter = id
	_redraw()


func _filtered_rows(rows: Array) -> Array:
	match _filter:
		"war":
			return rows.filter(func(row: Dictionary): return str(row.get("category", "")) == "war")
		"world":
			return rows.filter(func(row: Dictionary):
				return str(row.get("category", "")) in ["diplomacy", "politics"])
		"works":
			return rows.filter(func(row: Dictionary):
				return str(row.get("category", "")) in ["economy", "science"])
	return rows


func _rows() -> Array:
	return _view.get("story", [])


func _entry(row: Dictionary) -> PanelContainer:
	var card := PARTS.card()
	card.theme_type_variation = "Well"
	var line := PARTS.row(8)
	card.add_child(line)
	var dot := Control.new()
	dot.custom_minimum_size = Vector2(8, 16)
	dot.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var color: Color = DOTS.get(str(row["category"]), T.MUT)
	dot.draw.connect(func(): dot.draw_circle(Vector2(4, 9), 4.0, color))
	line.add_child(dot)
	var words := PARTS.column(0)
	line.add_child(words)
	words.add_child(PARTS.label(str(row["title"]), "Small", "EntryTitle", true))
	var under := _date(int(row["month"]))
	if not str(row["choice"]).is_empty():
		under = "%s · %s" % [under, tr("NEWS_YOU_CHOSE") % str(row["choice"])]
	words.add_child(PARTS.label(under, "Muted", "EntryDate", true))
	return card


func _date(month: int) -> String:
	var key := "PLAY3_MONTH_%d" % (posmod(month, 12) + 1)
	return "%s %d" % [tr(key).left(3), 1836 + floori(month / 12.0)]


func _draw_mark(mark: Control) -> void:
	mark.draw_rect(Rect2(2, 3, 18, 21), T.ACC, false, 2.0)
	for y: float in [9.0, 13.5, 18.0]:
		mark.draw_line(Vector2(6, y), Vector2(16, y), T.ACC, 2.0)
