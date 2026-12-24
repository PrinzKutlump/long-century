extends RefCounted
## The nation choice's difficulty and strengths, by one rule for every nation (B610). Everything comes
## from the 1836 world: standing (prestige, industry and army), civilised or not, people, brigades,
## factory levels and literacy.

const EASY_RANK := 6
const MEDIUM_RANK := 20
const LEADING := 10  # a measure in the world's first ten is a strength
const SCHOOLED := 0.15  # literacy below this is a weakness
const MEASURES := [["population", "PEOPLE"], ["brigades", "ARMY"], ["factories", "INDUSTRY"], ["literacy", "SCHOOL"]]


## Easy: civilised and in the first 6. Medium: civilised and in the first 20. Hard: everyone else.
static func difficulty(nation: Dictionary) -> String:
	var rank := int(nation.get("rank", 0))
	if not bool(nation.get("civ", false)) or rank <= 0 or rank > MEDIUM_RANK:
		return "hard"
	return "easy" if rank <= EASY_RANK else "medium"


## 1 for the most in the world; ties share a place.
static func place(nation: Dictionary, nations: Array, key: String) -> int:
	var mine := float(nation.get(key, 0.0))
	var above := 0
	for other: Dictionary in nations:
		if float(other.get(key, 0.0)) > mine:
			above += 1
	return above + 1


## Up to two strengths (the best places first) and two weaknesses, as [is_strength, text].
static func traits(nation: Dictionary, nations: Array) -> Array:
	var strong: Array = []
	for index in MEASURES.size():
		var key: String = MEASURES[index][0]
		var at := place(nation, nations, key)
		if at <= LEADING and float(nation.get(key, 0.0)) > 0.0:
			strong.append([at, index])
	strong.sort_custom(func(a: Array, b: Array) -> bool: return a[0] < b[0] or (a[0] == b[0] and a[1] < b[1]))
	var out: Array = []
	for found: Array in strong.slice(0, 2):
		var key: String = "NP_" + MEASURES[found[1]][1]
		if found[0] == 1:
			out.append([true, str(TranslationServer.translate(key + "_FIRST"))])
		else:
			out.append([true, str(TranslationServer.translate(key + "_TOP")) % ordinal(found[0])])
	if out.is_empty():
		out.append([true, str(TranslationServer.translate("NP_SMALL_REALM"))])
	var weak: Array[String] = []
	if not bool(nation.get("civ", false)):
		weak.append("NP_UNMODERN")
	if float(nation.get("factories", 0.0)) <= 0.0:
		weak.append("NP_NO_FACTORIES")
	if float(nation.get("literacy", 0.0)) < SCHOOLED:
		weak.append("NP_FEW_READ")
	if int(nation.get("rank", 0)) > MEDIUM_RANK:
		weak.append("NP_WEAK")
	for key: String in weak.slice(0, 2):
		out.append([false, str(TranslationServer.translate(key))])
	return out


static func ordinal(number: int) -> String:
	var ending := "th"
	if number % 100 < 11 or number % 100 > 13:
		ending = {1: "st", 2: "nd", 3: "rd"}.get(number % 10, "th")
	return "%d%s" % [number, ending]
