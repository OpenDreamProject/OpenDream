// Every kind of list is a list, not only those made with list()

/obj/container

/proc/RunTest()
	var/obj/container/O = new

	ASSERT(islist(list()))
	ASSERT(islist(alist()))
	ASSERT(islist(O.contents))
	ASSERT(islist(O.vars))
	ASSERT(islist(world.contents))
	ASSERT(islist(args))

	ASSERT(!islist(O))
	ASSERT(!islist(null))
	ASSERT(!islist("text"))
	ASSERT(!islist(/list))
