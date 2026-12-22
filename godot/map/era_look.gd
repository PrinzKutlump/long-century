extends RefCounted
# ERA2 (#2049, B129): map look by year. Pure data and static functions; no map node,
# province ids or simulation state. Design: docs/design/GLASS_ERA_LOOK.md section 2.

const GROUND := Color("#7d7a6e")
const SEA := Color("#18303a")
const BORDER := Color(0.10, 0.09, 0.07)

# The ground, sea and border values stay fixed in every era so ownership always reads the same.
const STYLES := {
	1: {"ground": GROUND, "sea": SEA, "border": BORDER},
	2: {"ground": GROUND, "sea": SEA, "border": BORDER},
	3: {"ground": GROUND, "sea": SEA, "border": BORDER},
	4: {"ground": GROUND, "sea": SEA, "border": BORDER},
}


## Returns the era number for a campaign year (1: 1836-1847, 2: 1848-1870, 3: 1871-1913, 4: 1914-1936).
static func era_for_year(year: int) -> int:
	if year < 1848:
		return 1
	if year < 1871:
		return 2
	if year < 1914:
		return 3
	return 4
