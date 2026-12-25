/datum/unit_test/get_dist/proc/check_dist(atom/A, atom/B, expected, what)
	if (get_dist(A, B) != expected || get_dist(B, A) != expected)
		CRASH("get_dist() of [what] is [get_dist(A, B)], not [expected]")

/datum/unit_test/get_dist/RunTest()
	var/turf/center = locate(3, 3, 1)

	// The larger of the two axes, with diagonals no farther than straight lines
	for (var/dx in -2 to 2)
		for (var/dy in -2 to 2)
			var/expected = (dx || dy) ? max(abs(dx), abs(dy)) : -1
			check_dist(center, locate(3 + dx, 3 + dy, 1), expected, "two turfs [dx],[dy] apart")
	check_dist(locate(1, 1, 1), locate(4, 5, 1), 4, "two turfs 3,4 apart")
	check_dist(center, locate(3, 3, 2), 0, "two turfs above each other")
	check_dist(center, locate(5, 4, 2), 2, "two turfs on different z-levels")

	// What's inside something counts from its turf
	var/mob/holder = new(center)
	var/obj/bag = new(holder)
	var/obj/item = new(bag)
	check_dist(holder, center, 0, "a mob and its turf")
	check_dist(item, bag, 0, "an item and its bag")
	check_dist(item, locate(5, 4, 1), 2, "an item in a held bag and a turf")
	holder.loc = null
	check_dist(item, center, 1#INF, "an item in a mob that's nowhere")

	// Areas have no distance
	var/area/A = center.loc
	check_dist(A, A, -1, "an area and itself")
	check_dist(A, center, 1#INF, "an area and its turf")

	del(item)
	del(bag)
	del(holder)
