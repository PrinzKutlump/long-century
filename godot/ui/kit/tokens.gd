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
const RADIUS_PANEL := 16
const RADIUS := 10
const SHADOW_SIZE := 12
const SHADOW_DROP := 6  # below the underside
const SHADOW_OFFSET := Vector2(0, 6)
# Heavy slab, glossy enamel (owner's card, 23 Dec 2026): [offset, colour] down the face
const PANEL_STOPS := [[0.0, Color("48597a")], [0.40, Color("27354e")], [0.44, Color("141d2c")], [1.0, Color("202c41")]]
const PANEL_UNDER := Color("070b11")
const PANEL_DEPTH := 6
const GOLD_STOPS := [[0.0, Color("fff0c0")], [0.46, Color("f0bf58")], [0.50, Color("d99c2c")], [1.0, Color("f4c768")]]
const GOLD_UNDER := Color("6b4a10")
const NAVY_STOPS := [[0.0, Color("7890b8")], [0.46, Color("425678")], [0.50, Color("2a3a56")], [1.0, Color("3d5173")]]
const NAVY_UNDER := Color("080c12")
const BUTTON_DEPTH := 5
const RIM := Color("05080d")
const GLOSS := Color(1, 1, 1, 0.28)
const INSET_DEPTH := 6
const INSET_ALPHA := 0.55
const WELL := Color("202b39")  # sunken card inside a panel
const WELL_LIGHT := Color(1, 1, 1, 0.14)
const GAP := 8
const PAD := 10
# Touch and layout, in points at 915x412
const TOUCH := 48.0
const TAP_SLOP := 16
const CHIP := Rect2(8, 8, 384, 48)
const RAIL_AT := Vector2(8, 64)
const RAIL_ITEM := Vector2(66, 60)
const RAIL_STEP := 68
const PANEL_W := 340.0
const PANEL_SHARE := 0.45  # at least 55% of the screen stays map
const EDGE := 8.0
const SLIDE_SECONDS := 0.16
const BAR_H := 8.0
const TREND_H := 22.0
# First steps and tips (round 9): parchment bubble, gold ring, the rest dimmed
const BUBBLE := Color("eadfc2")
const GUIDE_RING := Color("ffd36b")
const GUIDE_SHADE := Color(0, 0, 0, 0.45)
const TRAY := Color("0c1119")  # the sunken tray behind tabs
const KNOB_FACE := Color("dfe3ea")
const KNOB := 30
const TRACK_H := 8
