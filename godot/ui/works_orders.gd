extends "res://ui/menu_page.gd"
## B609: the lower half of the Works board (works_board.gd): orders, great works, the catalogue, and the
## basket bar with its one review and one confirm (src/ui8.js bmReviewHTML, bmConfirm; src/ui9.js).

signal province_requested(province: String)

const BASKET = preload("res://ui/works_basket.gd")
const BAR_HEIGHT := 56.0

## Kept for the session, as the old board kept them.
static var _basket := BASKET.new()
static var _mode := "bld"

var basket: RefCounted:
	get:
		return _basket

var _message := ""
var _bar: PanelContainer
var _review: CanvasLayer
var _reviewed := ""


# ---- view 4: orders ----

func _orders_view() -> void:
	var orders: Dictionary = _data["orders"]
	_order_section(tr("MN_GOING"), orders["going"], tr("MN_GOING_NONE"), "going")
	_order_section(tr("MN_WAITING"), orders["wait"], tr("MN_WAITING_NONE"), "wait")
	_order_section(tr("MN_DONE"), orders["done"], tr("MN_DONE_NONE"), "done")
	note(self, tr("MN_ORDERS_NOTE"))


func _order_section(title: String, rows: Array, empty: String, kind: String) -> void:
	add_child(UI.smallcaps("%s (%d)" % [title, rows.size()], 20, UI.RED))
	var list := VBoxContainer.new()
	list.name = "Orders_" + kind
	add_child(list)
	if rows.is_empty():
		note(list, empty)
	for row: Dictionary in rows:
		var detail := ""
		match kind:
			"going":
				detail = tr("MN_GOING_ROW") % [percent(row["pr"]), int(row["left"]), money(row["paid"])]
				if row["late"]:
					detail += tr("MN_LATE")
			"wait":
				detail = tr("MN_WAIT_ROW") % [int(row["i"]) + 1, int(row["n"])]
			_:
				detail = tr("MN_DONE_ROW") % [row["date"], money(row["paid"])]
		var icon_path := "res://art/ui/icon_b_%s.svg" % row["k"]
		var lead: TextureRect = null
		if ResourceLoader.exists(icon_path):
			lead = picture(load(icon_path), Vector2(24, 24))
			lead.modulate = UI.INK
		var entry := item(list, tr("MN_NAME_IN") % [row["nm"], row["pn"]], detail, "", "",
			float(row["pr"]) if kind == "going" else -1.0, UI.GOLD, lead)
		var show := pill(tr("MN_MAP"), false, func() -> void: province_requested.emit(str(row["p"])))
		show.name = "Show"
		entry.add_child(show)
		if kind == "wait":
			_queue_buttons(entry, row)
		line(list)


func _queue_buttons(entry: HBoxContainer, row: Dictionary) -> void:
	var up := pill("↑", false, order.bind({"kind": "queueMove", "id": row["id"], "direction": -1}),
		"" if int(row["i"]) > 0 else tr("MN_FIRST"))
	up.name = "Up"
	var down := pill("↓", false, order.bind({"kind": "queueMove", "id": row["id"], "direction": 1}),
		"" if int(row["i"]) < int(row["n"]) - 1 else tr("MN_LAST"))
	down.name = "Down"
	var remove := pill(tr("MN_REMOVE"), false, order.bind({"kind": "queueRemove", "id": row["id"]}))
	remove.name = "Remove"
	for button: Button in [up, down, remove]:
		entry.add_child(button)


# ---- great works and the catalogue ----

func _great_works() -> void:
	var rows: Array = _data.get("great", [])
	if rows.is_empty():
		return
	var body := frame(tr("MN_GREAT"), "", tr("MN_GREAT_INFO"))
	for work: Dictionary in rows:
		var state: String = work["st"]
		var detail := str(work["d"])
		var value := money(work["cost"])
		var small := tr("MN_OVER_MONTHS") % int(work["months"])
		var share := -1.0
		if state == "building" and work.get("left") != null:
			value = tr("MN_MONTHS_LEFT") % int(work["left"])
			small = ""
			share = 1.0 - float(work["left"]) / maxf(1.0, float(work["months"]))
		var title := str(work["n"]) + (tr("MN_FIRST_TAG") if work["first"] else "")
		var entry := item(body, title, detail, value, small, share)
		entry.name = "Great_" + str(work["id"])
		if state != "building":
			var why := ""
			if state == "date":
				why = tr("MN_NOT_BEFORE") % int(work["year"])
			elif state != "ok":
				why = tr("MN_CONDITIONS")
			var begin := pill(tr("MN_BEGIN"), state == "ok", ask.bind(str(work["n"]), "%s\n%s" % [work["d"],
				tr("MN_GREAT_COST") % [money(work["cost"]), int(work["months"])]], tr("MN_BEGIN"),
				order.bind({"kind": "works", "id": work["id"]})), why)
			begin.name = "Begin"
			entry.add_child(begin)
		line(body)


func _all_kinds() -> void:
	var body := frame(tr("MN_ALL_KINDS"), "", "", true)
	for info: Dictionary in _data["kinds"]:
		var mark := picture(load("res://art/ui/icon_b_%s.svg" % info["k"]), Vector2(24, 24))
		mark.modulate = UI.INK
		item(body, str(info["n"]), str(info["d"]), tr("MN_CAN_N") % int(info["count"]), "", -1.0, UI.GOLD, mark)
		line(body)


# ---- basket bar, review and confirm ----

func _make_bar() -> void:
	var count: int = _basket.orders.size()
	if count == 0 or _mode == "ord":
		return
	_bar = PanelContainer.new()
	_bar.name = "BasketBar"
	_bar.top_level = true
	_bar.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.PANEL, UI.RED, 8, 1, 8), 10, 5))
	add_child(_bar)
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 8)
	_bar.add_child(row)
	var summary := UI.label(tr("MN_BASKET") % [count, _basket.kinds_count(), money(_basket.plan()["estimate"])], 15,
		UI.INK, UI.BOLD)
	summary.name = "Summary"
	summary.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	row.add_child(summary)
	var clear := pill(tr("MN_CLEAR"), false, clear_basket)
	clear.name = "Clear"
	row.add_child(clear)
	var review := pill(tr("MN_REVIEW") % count, true, review_orders)
	review.name = "Review"
	row.add_child(review)


func _process(delta: float) -> void:
	super(delta)
	var scroll := scroller()
	if scroll == null or not is_instance_valid(_bar):
		return
	_bar.visible = is_visible_in_tree()
	_bar.size = Vector2(scroll.size.x, BAR_HEIGHT)
	_bar.global_position = scroll.global_position + Vector2(0, scroll.size.y - BAR_HEIGHT)


func clear_basket() -> void:
	_basket.orders.clear()
	_message = ""
	redraw()


func review_orders(change_note := "") -> void:
	_close_review()
	if _basket.orders.is_empty():
		return
	var plan: Dictionary = _basket.plan()
	_reviewed = plan["signature"]
	var live: int = plan["started"] + plan["queued"]
	_review = CanvasLayer.new()
	_review.name = "Review"
	_review.layer = 5
	var shade := ColorRect.new()
	shade.color = Color(0.12, 0.07, 0.02, 0.45)
	shade.set_anchors_preset(Control.PRESET_FULL_RECT)
	_review.add_child(shade)
	var panel := PanelContainer.new()
	panel.set_anchors_preset(Control.PRESET_FULL_RECT)
	panel.offset_left = 90
	panel.offset_right = -90
	panel.offset_top = 12
	panel.offset_bottom = -12
	panel.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.PANEL, UI.LINE2, 3, 2, 14), 20, 12))
	_review.add_child(panel)
	var column := VBoxContainer.new()
	panel.add_child(column)
	column.add_child(UI.smallcaps(tr("MN_REVIEW_TITLE") % live, 22, UI.RED, true))
	note(column, tr("MN_REVIEW_SUB") % [plan["started"], plan["queued"], plan["skipped"]]).name = "Counts"
	var scroll := ScrollContainer.new()
	scroll.name = "Scroll"
	scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll.scroll_deadzone = 10
	column.add_child(scroll)
	var body := VBoxContainer.new()
	body.name = "Lines"
	body.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	scroll.add_child(body)
	_review_lines(body, plan, change_note)
	var buttons := HBoxContainer.new()
	buttons.alignment = BoxContainer.ALIGNMENT_CENTER
	buttons.add_theme_constant_override("separation", 10)
	column.add_child(buttons)
	var back := pill(tr("MN_BACK"), false, _close_review)
	back.name = "Back"
	buttons.add_child(back)
	var confirm := pill(tr("MN_CONFIRM") % live, true, confirm_orders, "" if live > 0 else tr("MN_NOTHING_TO_ORDER"))
	confirm.name = "Confirm"
	buttons.add_child(confirm)
	add_child(_review)


func _review_lines(body: VBoxContainer, plan: Dictionary, change_note: String) -> void:
	if change_note != "":
		text_line(body, change_note, 15, UI.RED, UI.BOLD)
	pair(body, tr("MN_ESTIMATE"), money(plan["estimate"])).name = "Estimate"
	var needs := PackedStringArray()
	for good: String in plan["materials"]:
		needs.append("%d %s" % [roundi(plan["materials"][good]), good])
	pair(body, tr("MN_MATERIALS"), ", ".join(needs))
	pair(body, tr("MN_RETURN"), "+" + money(plan["returns"]), UI.TURQ)
	pair(body, tr("MN_AFTER"), money(plan["after"]), UI.RED if plan["after"] < 0 else UI.INK)
	if plan["large"]:
		text_line(body, tr("MN_LARGE"), 15, UI.RED, UI.BOLD).name = "Large"
	note(body, tr("MN_ESTIMATE_NOTE"))
	for row: Dictionary in plan["rows"]:
		var info: Dictionary = _basket.kind_row(row["k"])
		var detail := str(row["why"])
		if row["state"] != "skip":
			detail = tr("MN_REVIEW_ROW") % [int(row["level"]), int(row["level"]) + 1, int(row["months"]), money(row["cost"])]
		item(body, tr("MN_NAME_IN") % [info.get("n", row["k"]), row["pn"]], detail,
			tr("MN_STATE_" + str(row["state"]).to_upper()))
		line(body)


func _close_review() -> void:
	if is_instance_valid(_review):
		_review.name = "ClosingReview"
		_review.queue_free()
	_review = null


## Issues the reviewed orders once; if the estimate changed since Review, it shows the new one instead.
func confirm_orders() -> void:
	if not is_instance_valid(_review):
		return
	_data = _fetch()
	_basket.data = _data
	var plan: Dictionary = _basket.plan()
	if plan["signature"] != _reviewed:
		review_orders(tr("MN_CHANGED"))
		return
	_close_review()
	var started := 0
	var queued := 0
	var skipped := int(plan["skipped"])
	var refusal := ""
	for row: Dictionary in plan["rows"]:
		if row["state"] == "skip":
			continue
		var kind := "rail" if row["k"] == "rail" else ("building" if row["state"] == "start" else "queue")
		var command := {"kind": kind, "province": row["p"]}
		if kind != "rail":
			command["building"] = row["k"]
		var result := order(command)
		if not result.get("ok", false) and result.get("full", false) and kind == "building":
			kind = "queue"
			command["kind"] = kind
			result = order(command)
		if not result.get("ok", false):
			skipped += 1
			refusal = str(result.get("why", result.get("txt", "")))
		elif kind == "queue":
			queued += 1
		else:
			started += 1
	_basket.orders.clear()
	_message = ""
	_data = _fetch()
	show_result(tr("MN_RESULT") % [started, queued, skipped] + ("" if refusal == "" else " " + refusal))
	redraw()
