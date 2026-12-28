// | and |= keep a value as often as the list that has it the most

/proc/CheckOr(list/A, B, list/expected)
	ASSERT((A | B) ~= expected)
	A |= B
	ASSERT(A ~= expected)

/proc/RunTest()
	// Everything on the left stays
	CheckOr(list(1, 1, 2), list(), list(1, 1, 2))
	CheckOr(list("x", "x"), list("x"), list("x", "x"))

	// The first extra ones on the right are added
	CheckOr(list(), list(1, 1, 2), list(1, 1, 2))
	CheckOr(list(1, 1, 2), list(2, 3, 3), list(1, 1, 2, 3, 3))
	CheckOr(list("x"), list("x", "y", "x"), list("x", "x", "y"))
	CheckOr(list("x", "y"), list("y", "x", "y", "x"), list("x", "y", "y", "x"))
	CheckOr(list("x", null), list(null, null), list("x", null, null))

	// Only a key that isn't on the left brings its value
	CheckOr(list("a"), list("a" = 1, "b" = 2, "a"), list("a", "a", "b" = 2))
	CheckOr(list("x"), list("q" = 1, "r", "q"), list("x", "q" = 1, "r", "q"))
	CheckOr(list("x"), alist(5 = "v"), list("x", 5))

	// A single value is only added if it isn't there yet
	CheckOr(list("x"), "x", list("x"))
	CheckOr(list("x", "x"), "x", list("x", "x"))
	CheckOr(list("x"), "y", list("x", "y"))
	CheckOr(list("x"), null, list("x", null))

	var/list/L = list("a" = 1, "b", "b")
	CheckOr(L, L, list("a" = 1, "b", "b"))

	// A deleted object counts as null
	var/datum/D = new
	L = list(D)
	del(D)
	CheckOr(L, list(null), list(null))
	CheckOr(list(null), L, list(null))
