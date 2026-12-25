extends RefCounted
## What the war scene shows, read from the published CampaignView and the map's border lines: the enemy,
## the real brigade counts, the frontier and where each side stands. No nation is named here.

const CLUSTER_GAP := 60.0  # map px: border pieces this close are one front
const COLUMN_APART := 104.0  # screen px between marching columns
const SHORTEST_FRONT := 8.0  # map px
const MARCH_FROM := 150.0  # screen px: the longest march shown
const FEET := [Vector2(0, 30), Vector2(-24, 38), Vector2(24, 38), Vector2(0, 8)]  # screen px round a group's centre
const MERGE_WITHIN := 80.0  # screen px: columns closer than this would cover each other
const FOCUS_MAX := Vector2(520, 300)  # map px: a longer front is shown around the enemy's biggest army


## The zoom the camera flies to: the front fills most of the screen above the bar.
static func zoom_for(focus: Rect2, map: Node) -> float:
	var screen: Vector2 = map.get_viewport_rect().size
	var room := Vector2(screen.x * 0.62, screen.y * 0.66)
	var zoom := minf(room.x / maxf(focus.size.x, 1.0), room.y / maxf(focus.size.y, 1.0))
	return clampf(zoom, map.fit_scale * 6.5, map.fit_scale * 13.0)


## Empty when the war is gone. `map` gives shapes, borders and which nation holds a map pixel.
static func gather(view: Dictionary, war_id: String, map: Node) -> Dictionary:
	var war: Dictionary = {}
	for row: Variant in (view.get("world", {}) as Dictionary).get("wars", []):
		if row is Dictionary and str(row.get("id")) == war_id:
			war = row
	var me := str(view.get("country", ""))
	var defenders: Array = war.get("def", [])
	var attackers: Array = war.get("att", [])
	if war.is_empty() or not me in defenders or attackers.is_empty():
		return {}
	var owner_of := {}  # sim province -> nation
	for province: Variant in view.get("provinces", []):
		owner_of[str(province.get("id", ""))] = str(province.get("owner", ""))
	var facts := {"war": war_id, "me": me, "enemy": str(attackers[0]), "others": attackers.size() - 1,
		"lead": str(defenders[0]) == me, "land_border": true,
		"enemy_total": 0, "our_total": 0, "our_front": 0, "columns": [], "line": {}}
	var theirs: Array = []  # enemy land stacks {at, count, cavalry}
	var ours: Array = []
	for unit: Variant in view.get("units", []):
		if not unit is Dictionary or unit.get("naval", false) or unit.get("rebel", false):
			continue
		var at: Vector2 = map.sim_centre(str(unit.get("loc", "")))
		var stack := {"at": at, "count": int(unit.get("count", 0)), "owner": str(unit.get("owner", "")),
			"cavalry": (unit.get("kinds", {}) as Dictionary).has("cav"), "loc": str(unit.get("loc", ""))}
		if stack.owner in attackers:
			facts.enemy_total += stack.count
			if at != Vector2.INF:
				_add_stack(theirs, stack)
		elif stack.owner == me:
			facts.our_total += stack.count
			ours.append(stack)
	var borders := _borders(map, owner_of, me, attackers)
	var front: Array = []
	var shared := 0.0
	for border: PackedVector2Array in borders:
		shared += _length(border)
	if shared < SHORTEST_FRONT:  # none, or two nations that only touch at a point
		facts.land_border = false
		front = _threatened(map, owner_of, me, attackers)
	else:
		front = _main_cluster(chains(borders), theirs)
	if front.is_empty():
		return {}
	facts["chains"] = front
	var focus := _bounds(front)
	if focus.size.x > FOCUS_MAX.x or focus.size.y > FOCUS_MAX.y:
		var near := _nearest_point(front, theirs[0].at if not theirs.is_empty() else focus.get_center())
		focus = focus.intersection(Rect2(near - FOCUS_MAX * 0.5, FOCUS_MAX))
	facts["focus"] = focus
	var run := _longest_run(front, focus.grow(1.0))
	if run.is_empty():
		run = PackedVector2Array([_nearest_point(front, focus.get_center())])
	var middle := _nearest_point([run], focus.get_center())
	# One direction for the whole front, judged at many points, so the columns march side by side.
	var sum := Vector2.ZERO
	for step in 9:
		sum += _enemy_side(map, owner_of, attackers, _along(run, (step + 0.5) / 9.0))
	var toward := sum.normalized() if sum.length() > 0.5 else _enemy_side(map, owner_of, attackers, middle)
	var zoom := zoom_for(focus, map)
	facts["zoom"] = zoom
	# Our own stacks standing by this front.
	for stack: Dictionary in ours:
		if stack.at != Vector2.INF and focus.grow(70.0).has_point(stack.at):
			facts.our_front += stack.count
	facts.line = _stand(map, owner_of, [me], front, middle, -toward, zoom, [56.0, 70.0, 90.0], focus.get_center())
	facts.line["toward"] = -facts.line.toward
	facts.line["count"] = facts.our_front
	if facts.land_border:
		theirs.sort_custom(func(a: Dictionary, b: Dictionary) -> bool:
			return a.at.distance_squared_to(middle) < b.at.distance_squared_to(middle))
		var chosen := theirs.slice(0, 3)
		var axis := toward.orthogonal()
		if axis.x < 0.0 or (absf(axis.x) < 0.01 and axis.y < 0.0):
			axis = -axis
		chosen.sort_custom(func(a: Dictionary, b: Dictionary) -> bool: return a.at.dot(axis) < b.at.dot(axis))
		var taken: Array = []  # where earlier columns halt, map px
		for index in chosen.size():
			var aside := axis * (index - (chosen.size() - 1) * 0.5) * lerpf(COLUMN_APART, COLUMN_APART * 1.25, absf(axis.y)) / zoom
			var column := _stand(map, owner_of, attackers, front, middle + aside, toward, zoom, [58.0, 74.0, 96.0], focus.get_center(), taken)
			var stop: Vector2 = column.at + column.toward * column.halt / zoom
			var near := -1
			for other in taken.size():
				if ((taken[other] - stop) * zoom * Vector2(1.0, 0.7)).length() < MERGE_WITHIN:
					near = other
			if near >= 0:  # no room for both on this front: they march as one, under one number
				facts.columns[near].count += chosen[index].count
				facts.columns[near].cavalry = facts.columns[near].cavalry or chosen[index].cavalry
				continue
			taken.append(stop)
			column.merge({"count": chosen[index].count, "cavalry": chosen[index].cavalry, "owner": chosen[index].owner})
			facts.columns.append(column)
	return facts


## The longest stretch of frontier inside the box, in walking order.
static func _longest_run(lines: Array, box: Rect2) -> PackedVector2Array:
	var best := PackedVector2Array()
	var longest := 0.0
	for line: PackedVector2Array in lines:
		var run := PackedVector2Array()
		for point in line:
			if not box.has_point(point):
				run = PackedVector2Array()
				continue
			run.append(point)
			var length := _length(run)
			if length > longest:
				longest = length
				best = run.duplicate()
	return best


## The point a share of the way along a line.
static func _along(line: PackedVector2Array, share: float) -> Vector2:
	var left := _length(line) * share
	for index in range(1, line.size()):
		var step := line[index - 1].distance_to(line[index])
		if step >= left and step > 0.0:
			return line[index - 1].lerp(line[index], left / step)
		left -= step
	return line[-1]


## A place to stand beside the frontier: {at (border point), toward (into `nations`' land), halt and from
## (screen px from the border)}. The halt and the whole march are on their own land, never sea or a
## neighbour: border points near `wanted` and directions near `ahead` are tried until one has the room.
static func _stand(map: Node, owner_of: Dictionary, nations: Array, front: Array, wanted: Vector2,
		ahead: Vector2, zoom: float, halts: Array, middle: Vector2, taken: Array = []) -> Dictionary:
	var spots: Array = []  # frontier points, nearest the wanted place first
	for chain: PackedVector2Array in front:
		for index in range(1, chain.size()):
			var steps := ceili(chain[index - 1].distance_to(chain[index]) * zoom / 30.0)
			for step in steps:
				spots.append(chain[index - 1].lerp(chain[index], (step + 0.5) / steps))
	spots.sort_custom(func(a: Vector2, b: Vector2) -> bool: return a.distance_squared_to(wanted) < b.distance_squared_to(wanted))
	var best := {"at": _nearest_point(front, wanted), "toward": ahead, "halt": halts[0], "from": halts[0]}
	var score := -INF
	for spot: Vector2 in spots.slice(0, 60):
		for turn: float in [0.0, 30.0, -30.0, 60.0, -60.0, 90.0, -90.0, 130.0, -130.0, 180.0]:
			var direction := ahead.rotated(deg_to_rad(turn))
			for halt: float in halts:
				var stop := spot + direction * halt / zoom
				if not stands_on(map, owner_of, nations, stop, zoom):
					continue
				var reach := halt
				while reach < MARCH_FROM and stands_on(map, owner_of, nations, spot + direction * (reach + 12.0) / zoom, zoom):
					reach += 12.0
				var crowd := 0.0
				for other: Vector2 in taken:
					crowd += maxf(0.0, COLUMN_APART - ((other - stop) * zoom * Vector2(1.0, 0.7)).length())
				var dy := (stop.y - middle.y) * zoom  # keep banners on screen and plates above the bar
				var hidden := maxf(0.0, -90.0 - dy) + maxf(0.0, dy - 70.0)
				var value := minf(reach - halt, 60.0) - hidden * 4.0 - absf(turn) * 0.4 - spot.distance_to(wanted) * zoom * 0.5 - crowd * 3.0
				if value > score:
					score = value
					best = {"at": spot, "toward": direction, "halt": halt, "from": reach}
				break
	return best


## Whether a group centred on this map point has its feet on these nations' land.
static func stands_on(map: Node, owner_of: Dictionary, nations: Array, point: Vector2, zoom: float) -> bool:
	for foot: Vector2 in FEET:
		var id: int = map.picker.province_at(Vector2i(point + foot / zoom))
		if id <= 0 or not _owner(map, owner_of, id) in nations:
			return false
	return true


static func _add_stack(stacks: Array, stack: Dictionary) -> void:
	for other: Dictionary in stacks:
		if other.loc == stack.loc and other.owner == stack.owner:
			other.count += stack.count
			other.cavalry = other.cavalry or stack.cavalry
			return
	stacks.append(stack)


static func _line(flat: Array) -> PackedVector2Array:
	var out := PackedVector2Array()
	for index in range(0, flat.size(), 2):
		out.append(Vector2(flat[index], flat[index + 1]))
	return out


static func _owner(map: Node, owner_of: Dictionary, shape: int) -> String:
	return str(owner_of.get(map.sim_province_at(shape), ""))


static func _borders(map: Node, owner_of: Dictionary, me: String, enemies: Array) -> Array:
	var out: Array = []
	for edge: Array in map.border_edges:
		var a := _owner(map, owner_of, int(edge[0]))
		var b := _owner(map, owner_of, int(edge[1]))
		if (a == me and b in enemies) or (b == me and a in enemies):
			out.append(_line(edge[2]))
	return out


## No land border (an enemy overseas): the outline of our province nearest to them.
static func _threatened(map: Node, owner_of: Dictionary, me: String, enemies: Array) -> Array:
	var mine: Array = []
	var them: Array = []
	for id: String in owner_of:
		var at: Vector2 = map.sim_centre(id)
		if at == Vector2.INF:
			continue
		if owner_of[id] == me:
			mine.append([id, at])
		elif owner_of[id] in enemies:
			them.append(at)
	var best := ""
	var nearest := INF
	for row: Array in mine:
		for at: Vector2 in them:
			if row[1].distance_squared_to(at) < nearest:
				nearest = row[1].distance_squared_to(at)
				best = row[0]
	var out: Array = []
	if best.is_empty():
		return out
	for edge: Array in map.border_edges:
		var a: String = map.sim_province_at(int(edge[0]))
		var b: String = map.sim_province_at(int(edge[1]))
		if (a == best) != (b == best):
			out.append(_line(edge[2]))
	return chains(out)


## Joins border pieces that share an end into long lines.
static func chains(pieces: Array) -> Array:
	var ends := {}  # end point -> piece numbers
	for index in pieces.size():
		for point: Vector2 in [pieces[index][0], pieces[index][-1]]:
			var key := Vector2i((point * 4.0).round())
			if not ends.has(key):
				ends[key] = []
			ends[key].append(index)
	var used := {}
	var out: Array = []
	for start in pieces.size():
		if used.has(start):
			continue
		used[start] = true
		var chain: PackedVector2Array = pieces[start].duplicate()
		for _side in 2:
			while true:
				var next := -1
				for index: int in ends.get(Vector2i((chain[-1] * 4.0).round()), []):
					if not used.has(index):
						next = index
						break
				if next < 0:
					break
				used[next] = true
				var piece: PackedVector2Array = pieces[next].duplicate()
				if piece[0].distance_squared_to(chain[-1]) > piece[-1].distance_squared_to(chain[-1]):
					piece.reverse()
				chain.append_array(piece.slice(1))
			chain.reverse()
		out.append(chain)
	return out


## The longest front, preferring one an enemy army stands near.
static func _main_cluster(all: Array, theirs: Array) -> Array:
	var groups: Array = []  # {box, chains, length}
	for chain: PackedVector2Array in all:
		var group := {"box": _bounds([chain]), "chains": [chain], "length": _length(chain)}
		var index := 0
		while index < groups.size():
			var other: Dictionary = groups[index]
			if (other.box as Rect2).grow(CLUSTER_GAP * 0.5).intersects((group.box as Rect2).grow(CLUSTER_GAP * 0.5)):
				group.box = (group.box as Rect2).merge(other.box)
				group.chains.append_array(other.chains)
				group.length += other.length
				groups.remove_at(index)
				index = 0
			else:
				index += 1
		groups.append(group)
	var best: Array = []
	var score := -1.0
	for group: Dictionary in groups:
		var value: float = group.length
		for stack: Dictionary in theirs:
			if (group.box as Rect2).grow(CLUSTER_GAP).has_point(stack.at):
				value += 300.0 + stack.count * 10.0
		if value > score:
			score = value
			best = group.chains
	return best


static func _length(chain: PackedVector2Array) -> float:
	var total := 0.0
	for index in range(1, chain.size()):
		total += chain[index].distance_to(chain[index - 1])
	return total


static func _bounds(lines: Array) -> Rect2:
	var box := Rect2(lines[0][0], Vector2.ZERO)
	for line: PackedVector2Array in lines:
		for point in line:
			box = box.expand(point)
	return box


static func _nearest_point(lines: Array, to: Vector2) -> Vector2:
	var best: Vector2 = lines[0][0]
	for line: PackedVector2Array in lines:
		for point in line:
			if point.distance_squared_to(to) < best.distance_squared_to(to):
				best = point
	return best


## The direction from a frontier point into enemy land, judged from the map pixels around it.
static func _enemy_side(map: Node, owner_of: Dictionary, enemies: Array, at: Vector2) -> Vector2:
	var sum := Vector2.ZERO
	for reach: float in [8.0, 20.0, 40.0]:
		for step in 16:
			var direction := Vector2.from_angle(TAU * step / 16.0)
			var id: int = map.picker.province_at(Vector2i(at + direction * reach))
			if id > 0 and _owner(map, owner_of, id) in enemies:
				sum += direction
	if sum.length() > 0.5:
		return sum.normalized()
	# Across the sea: toward their nearest province.
	var best := Vector2.DOWN
	var nearest := INF
	for id: String in owner_of:
		if not owner_of[id] in enemies:
			continue
		var centre: Vector2 = map.sim_centre(id)
		if centre != Vector2.INF and centre.distance_squared_to(at) < nearest:
			nearest = centre.distance_squared_to(at)
			best = (centre - at).normalized()
	return best
