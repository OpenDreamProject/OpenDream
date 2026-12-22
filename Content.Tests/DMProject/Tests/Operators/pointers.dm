var/global/pointer_test_global = 10

/datum/pointer_holder
	var/thing = "a"
	var/list/stuff

/datum/pointer_holder/proc/ptr_to_thing()
	return &thing

/proc/pointer_to_local()
	var/x = 1
	var/p = &x
	*p = 5
	ASSERT(x == 5)
	ASSERT(*p == 5)
	*p += 2
	ASSERT(x == 7)
	return p

/proc/pointer_to_arg(a)
	var/p = &a
	*p = "changed"
	return a

/proc/RunTest()
	var/datum/pointer_holder/H = new

	var/p1 = &H.thing
	ASSERT(*p1 == "a")
	*p1 = null
	ASSERT(isnull(H.thing))

	var/p2 = H.ptr_to_thing()
	*p2 = "b"
	ASSERT(H.thing == "b")

	H.stuff = list(1, 2, 3)
	var/p3 = &H.stuff
	var/list/L = *p3
	L -= 2
	ASSERT(H.stuff.len == 2)

	var/list/M = list("x", "y")
	var/p4 = &M[2]
	*p4 = "z"
	ASSERT(M[2] == "z")

	var/p5 = &pointer_test_global
	*p5 = 20
	ASSERT(pointer_test_global == 20)

	var/p6 = pointer_to_local()
	ASSERT(isnull(*p6))
	ASSERT(pointer_to_arg("orig") == "changed")

	var/p7 = &p1
	*p1 = "c"
	ASSERT(*(*p7) == "c")
	ASSERT(p1 != &H.thing)
	ASSERT("[p1]" == "&/datum/pointer_holder (/datum/pointer_holder).thing")

	ASSERT(copytext(ref(p1), 1, 6) == "\[0x3c")
	ASSERT(isnull(locate(ref(p1))))

	var/caught = 0
	try
		var/not_a_pointer = list(1)
		world.log << *not_a_pointer
	catch(var/exception/E)
		ASSERT(E.name == "bad pointer")
		caught++
	try
		var/null_pointer = null
		*null_pointer = 3
	catch(var/exception/E2)
		ASSERT(E2.name == "bad pointer")
		caught++
	ASSERT(caught == 2)

	del H
	caught = 0
	try
		world.log << *p1
	catch(var/exception/E3)
		ASSERT(E3.name == "Cannot read null.thing")
		caught++
	ASSERT(caught == 1)
