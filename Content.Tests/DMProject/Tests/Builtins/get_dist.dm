// get_dist() of things that aren't on the map. Content.IntegrationTests has the ones on it.
/obj/get_dist_probe
/datum/get_dist_probe

/proc/RunTest()
	var/obj/get_dist_probe/O = new(null)
	var/obj/get_dist_probe/other = new(null)
	var/obj/get_dist_probe/inside = new(O)
	var/datum/get_dist_probe/D = new

	// The same value twice is -1, whatever it is
	ASSERT(get_dist(O, O) == -1)
	ASSERT(get_dist(D, D) == -1)
	ASSERT(get_dist(null, null) == -1)
	ASSERT(get_dist(5, 5) == -1)
	ASSERT(get_dist("a", "a") == -1)

	// Infinitely far otherwise
	ASSERT(isinf(get_dist(O, other)))
	ASSERT(isinf(get_dist(inside, O)))
	ASSERT(isinf(get_dist(O, null)))
	ASSERT(isinf(get_dist(null, O)))
	ASSERT(isinf(get_dist(D, O)))
	ASSERT(isinf(get_dist(0, null)))
	ASSERT(isinf(get_dist("a", 5)))
	ASSERT(isnum(get_dist(null, O)))
	ASSERT(get_dist(null, O) > 127)

	// A deleted atom is null
	del(other)
	ASSERT(isinf(get_dist(other, O)))
	ASSERT(get_dist(other, null) == -1)
