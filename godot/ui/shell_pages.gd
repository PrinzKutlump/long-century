extends RefCounted

## PLAY2c (#2077): the side menu's page table. The shell opens each page in the sheet.
## wire says how a page receives orders: "prop" sets exec_command, "one" calls
## configure(order), "two" calls configure(preview, order) with no preview (the page
## falls back to its own view), and "none" takes no orders.

const ORDER := [
	"nat", "eco", "pol", "dip", "mil", "trade", "research", "build", "works",
	"dispatches", "guide", "news", "ledger",
]

const PAGES := {
	"over": {"label": "GN_NATION", "script": preload("res://ui/cabinet_sheet.gd"), "wire": "none"},
	"nat": {"label": "GN_NATION", "script": preload("res://ui/nation_sheet.gd"), "wire": "one"},
	"eco": {"label": "GN_ECONOMY", "script": preload("res://ui/economy_sheet.gd"), "wire": "prop"},
	"pol": {"label": "GN_POLITICS", "script": preload("res://ui/politics_sheet.gd"), "wire": "prop"},
	"dip": {"label": "GN_DIPLOMACY", "script": preload("res://ui/diplomacy_sheet.gd"), "wire": "prop"},
	"mil": {"label": "GN_MILITARY", "script": preload("res://ui/military_sheet.gd"), "wire": "one"},
	"trade": {"label": "TRADE_TITLE", "script": preload("res://ui/trade_sheet.gd"), "wire": "none"},
	"research": {"label": "RESEARCH_TITLE", "script": preload("res://ui/research_sheet.gd"), "wire": "two"},
	"build": {"label": "GN_BUILD", "script": preload("res://ui/build_mode.gd"), "wire": "two"},
	"works": {"label": "GN_WORKS", "script": preload("res://ui/works_board.gd"), "wire": "two"},
	"dispatches": {"label": "GN_DISPATCHES", "script": preload("res://ui/dispatch.gd"), "wire": "none"},
	"guide": {"label": "GN_GUIDE", "script": preload("res://ui/guide.gd"), "wire": "none"},
	"news": {"label": "GN_CHRONICLE", "script": preload("res://ui/news.gd"), "wire": "none"},
	"ledger": {"label": "GN_LEDGER", "script": preload("res://ui/ledger_page.gd"), "wire": "none"},
}
