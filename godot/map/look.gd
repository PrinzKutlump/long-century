extends RefCounted

## Every colour, width and size of the map, in one place (B613, look "A. Night atlas", docs/UI_DESIGN.md).
## A design choice is a change here; nothing needs a new bake. Widths are pixels of the 915x412 screen.

# "Living terrain" (owner card, 24 Dec): relief under the nation colours, a deep and shallow sea with a coast glow.
const SEA := Color("#0c2742")  # deep water, and the screen beside the map
const SEA_SHALLOW := Color("#2f7a93")
const SEA_FOAM := Color("#7fc4cc")
const GROUND_SHARE := 0.3  # natural land colour mixed under each nation colour
const EMPTY := Color("#46515a")  # land with no nation
const TONE := Color("#22303c")  # mixed into nation colours so they sit on the dark sea
const TONE_MIX := 0.0  # owner, 23 Dec: vivid, the nation colour itself
# Display colour per nation tag; a nation not listed uses its colour from the world data.
const NATION_COLOURS := {
	"OTT": "#c4473a", "RUS": "#4f7d55", "GBR": "#b8566a", "FRA": "#4a6db0", "AUS": "#c9b06a", "PRU": "#6d7f8f",
	"EGY": "#c9883d", "PER": "#4f9a8c", "GRE": "#5aa0c8", "SPA": "#c7a23f", "SER": "#8d6a9f", "RMN": "#9a8f4f",
	"SIC": "#b07a4a", "MOR": "#8f6650", "CHI": "#c9a13b",
}
const SELECTED_LIGHTEN := 0.3

const PROVINCE_LINE := Color(0.05, 0.035, 0.025, 0.72)  # dark enough to read over mountains
const PROVINCE_WIDTH := 0.9
const NATION_LINE := Color("#10181f")
const NATION_WIDTH := 1.8
const COAST_LINE := Color(0.08, 0.063, 0.047, 0.8)
const COAST_WIDTH := 1.0
const PLAYER_LINE := Color("#ffd36b")
const PLAYER_WIDTH := 2.0
const FULL_WIDTH_FROM := 5.0  # zoom, times the world view; below it lines thin out so the world stays light
const THINNEST := 0.4  # share of the full width on the world view
const PROVINCE_LINES_FROM := 2.2  # zoom, times the whole-world view

const NAME := Color("#f4ecd8")
const PROVINCE_NAME := Color("#e4dccb")
const NAME_HALO := Color(0.051, 0.078, 0.102, 0.92)
const NAME_HALO_SIZE := 4
const NAME_FLAG := Vector2(24, 16)  # the flag above each nation name (owner, 23 Dec)
const NAME_FLAG_GAP := 2.0
const NAME_FLAG_EDGE := Color(0.02, 0.03, 0.05, 0.8)

# Army and fleet counters.
const COUNTER_EDGE := Color(1, 1, 1, 0.75)
const COUNTER_TEXT := Color.WHITE
const COUNTER_DARKEN := 0.12  # counters use the nation colour, a little darker so white text reads
const COUNTER_SIZE := Vector2(38, 20)  # fleets; armies are a painted figure over a small plate
const PIECE_SIZE := Vector2(38, 48)  # the space one army or fleet takes, so names keep clear of it
const FIGURE_SIZE := Vector2(26, 38)
const PLATE_SIZE := Vector2(34, 13)
const PLATE := Color("#10141d")
const PLATE_YOURS := Color("#ffd36b")
const PLATE_ENEMY := Color("#ff4d4d")
const PLATE_OTHER := Color(1, 1, 1, 0.85)
const COAT_LIFT := 0.2  # coats are lightened a little so a dark nation colour still reads
const COUNTER_RADIUS := 6
const COUNTER_GAP := 6.0  # clear space kept between two counters
const COUNTER_MERGE := 56.0  # one nation's armies closer than this become one counter until zoomed in
const MERGE_UNTIL := 10.0  # zoom, times the whole-world view
const OWN_ONLY_BELOW := 2.5  # on the world view only the player's counters are shown
const SHADOW := Color(0, 0, 0, 0.45)

const HOUSE := Color("#d9c79a")
const HOUSE_PLANNED := Color("#98c3c5")
const HOUSE_HALF := 5.0
const HOUSES_FROM := 2.5  # houses and railways show only while the Economy page is open
const STARS_FROM := 2.5
const STAR_RADIUS := 7.0
const STAR := Color("#ffd36b")
const RAIL := Color("#eef2f7")
const RAIL_BED := Color("#10141d")
const RAIL_WIDTH := 2.0
const COUNTER_EDGE_DARK := Color("#10141d")


## The colour a nation is painted, from its tag and its colour in the world data.
static func nation(tag: String, data_colour: Color) -> Color:
	if NATION_COLOURS.has(tag):
		data_colour = Color.html(NATION_COLOURS[tag])
	return data_colour.lerp(TONE, TONE_MIX)


static func counter(tag: String, data_colour: Color) -> Color:
	if NATION_COLOURS.has(tag):
		data_colour = Color.html(NATION_COLOURS[tag])
	return data_colour.darkened(COUNTER_DARKEN)
