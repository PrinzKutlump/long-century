extends RefCounted
## Night atlas (docs/UI_DESIGN.md §2): every look value lives here, so a design decision is a one-line change.

# Colours
const PANEL := Color("151d27")
const CARD := Color("1f2a37")
const CARD2 := Color("283546")
const LINE := Color("35455a")
const INK := Color("f6efdc")
const MUT := Color("aab6c4")
const ACC := Color("e8b14c")
const ACC_INK := Color("1b1405")
const GOOD := Color("7fcf8a")
const BAD := Color("f08a7c")
const SHADOW := Color(0, 0, 0, 0.45)
# Type
const TITLE_FONT := "res://art/fonts/cinzel-700.woff2"
const BODY_FONT := "res://art/fonts/Inter-Regular.otf"
const MEDIUM_FONT := "res://art/fonts/Inter-SemiBold.otf"
const BOLD_FONT := "res://art/fonts/Inter-Bold.otf"
const SIZE_TITLE := 17
const SIZE_BODY := 14
const SIZE_LABEL := 12
const SIZE_FIGURE := 20
# Shape
const RADIUS_PANEL := 14
const RADIUS := 10
const SHADOW_SIZE := 12
const SHADOW_OFFSET := Vector2(0, 6)
const GAP := 8
const PAD := 10
# Touch and layout, in points at 915x412
const TOUCH := 48.0
const TAP_SLOP := 16
const CHIP := Rect2(8, 8, 236, 48)
const RAIL_AT := Vector2(8, 64)
const RAIL_ITEM := Vector2(60, 64)
const RAIL_STEP := 68
const PANEL_MIN_W := 332.0
const PANEL_MAX_W := 408.0
const PANEL_SHARE := 0.45  # at least 55% of the screen stays map
const EDGE := 8.0
const SLIDE_SECONDS := 0.16
const BAR_H := 8.0
const KNOB := 30
const TRACK_H := 8
