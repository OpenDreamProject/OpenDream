// locate(Type) in something that isn't a container is null, however often a proc does it

/datum/locate_target

/proc/LocateIn(container)
	for (var/i in 1 to 200)
		if (locate(/datum/locate_target) in container)
			return 1

		// Uses more of the stack than the locate() does
		if (max(i, 1, 2, 3, 4, 5) < i)
			return 2

	return 0

/proc/RunTest()
	// Doesn't change what's around it
	ASSERT(list("a", locate(/datum/locate_target) in 3, "b") ~= list("a", null, "b"))

	ASSERT(LocateIn(null) == 0)
	ASSERT(LocateIn(3) == 0)
	ASSERT(LocateIn("text") == 0)
	ASSERT(LocateIn(/datum/locate_target) == 0)
	ASSERT(LocateIn(list()) == 0)
	ASSERT(LocateIn(list(new /datum/locate_target)) == 1)
