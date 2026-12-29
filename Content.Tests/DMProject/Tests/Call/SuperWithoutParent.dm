// ..(a, b) in a proc that has no parent is null, and doesn't change the expression around it

/datum/foo/proc/f(a, b)
	return list("start", ..(a, b), "end")

/proc/RunTest()
	var/datum/foo/foo = new
	ASSERT(foo.f(1, 2) ~= list("start", null, "end"))
