// A | B keeps the associated values when only one of them has any

/proc/RunTest()
	var/list/L = list("x") | list("a" = 1)
	ASSERT(L ~= list("x", "a" = 1))
	ASSERT(L["x"] == null)
	ASSERT(L["a"] == 1)

	L = list("a" = 1) | list("x")
	ASSERT(L ~= list("a" = 1, "x"))
	ASSERT(L["a"] == 1)
	ASSERT(L["x"] == null)

	// The left one's values win
	L = list("a" = 1, "b") | list("a" = 2, "b" = 3, "c" = 4)
	ASSERT(L.len == 3)
	ASSERT(L["a"] == 1)
	ASSERT(L["b"] == null)
	ASSERT(L["c"] == 4)

	// Even when it has none
	L = list("a") | list("a" = 2)
	ASSERT(L.len == 1)
	ASSERT(L["a"] == null)

	// Only an alist can have a value for a number
	L = list("x") | alist(5 = "v")
	ASSERT(L ~= list("x", 5))

	L = list("x") | list("y")
	ASSERT(L ~= list("x", "y"))
