// A runtime error halfway through an expression leaves nothing behind for the code after it

/datum/thing
	var/name = "thing"

/proc/Sum(a, b, c, d, e, f)
	return a + b + c + d + e + f

/proc/RunTest()
	var/datum/thing/missing
	var/caught = 0

	for (var/i in 1 to 200)
		try
			Sum(1, 2, 3, 4, 5, missing.name)
		catch
			caught++

		ASSERT(Sum(1, 2, 3, 4, 5, 6) == 21)

	ASSERT(caught == 200)
