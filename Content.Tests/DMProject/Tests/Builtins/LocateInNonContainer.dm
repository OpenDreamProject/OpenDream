// locate(Type) in something that isn't a container is null, and doesn't change the expression around it

/datum/locate_target

/proc/LocateIn(container)
	return list("start", locate(/datum/locate_target) in container, "end")

/proc/RunTest()
	ASSERT(LocateIn(null) ~= list("start", null, "end"))
	ASSERT(LocateIn(3) ~= list("start", null, "end"))
	ASSERT(LocateIn("text") ~= list("start", null, "end"))
	ASSERT(LocateIn(/datum/locate_target) ~= list("start", null, "end"))
	ASSERT(LocateIn(list()) ~= list("start", null, "end"))

	var/datum/locate_target/target = new
	ASSERT(LocateIn(list(target)) ~= list("start", target, "end"))
