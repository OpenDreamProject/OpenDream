/obj/thing
	var/a = 1
	var/b = "x"

/proc/RunTest()
	var/list/L = list(/obj/thing{a = 5; b = "y"}, /obj/thing{a = 7})
	var/T = L[1]
	ASSERT("[T]" == "")
	ASSERT(!ispath(T))
	ASSERT(!istype(T, /datum))
	ASSERT(T != /obj/thing)

	var/obj/thing/O = new T
	ASSERT(O.type == /obj/thing)
	ASSERT(O.a == 5)
	ASSERT(O.b == "y")

	var/obj/thing/O2 = new T
	ASSERT(O != O2)

	var/U = L[2]
	var/obj/thing/P = new U
	ASSERT(P.a == 7)
	ASSERT(P.b == "x")
