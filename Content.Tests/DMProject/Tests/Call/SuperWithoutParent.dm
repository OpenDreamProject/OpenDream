// ..() in a proc that has no parent is null, and leaves nothing behind when it's given positional arguments

/datum/foo/proc/f(a, b)
	for (var/i in 1 to 200)
		ASSERT(isnull(..(a, b)))

	ASSERT(list("a", ..(a, b), "b") ~= list("a", null, "b"))

	return a + b

/proc/RunTest()
	var/datum/foo/foo = new
	ASSERT(foo.f(1, 2) == 3)
