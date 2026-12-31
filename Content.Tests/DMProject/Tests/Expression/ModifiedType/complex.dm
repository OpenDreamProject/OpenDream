/obj/thing
	var/a = 1
	var/b = "x"
	var/list/L = list(5)
	var/seen_in_new

/obj/thing/New()
	seen_in_new = L[1]

/datum/saved
	var/a = 1

/datum/special
	var/static/shared = 1
	var/final/locked = 1

/obj/holder
	var/held = /obj/thing{a = 3}

var/global_held = /obj/thing{a = 4}

/proc/RunTest()
	var/list/types = list(/obj/thing{a = 5; b = "y"}, /obj/thing{a = 7})
	var/T = types[1]
	ASSERT("[T]" == "")
	ASSERT(!ispath(T))
	ASSERT(!istype(T, /datum))
	ASSERT(T != /obj/thing)
	ASSERT(!(T in typesof(/obj)))

	var/same = /obj/thing{a = 5; b = "y"}
	var/reordered = /obj/thing{b = "y"; a = 5}
	var/empty = /obj/thing{}
	var/default_value = /obj/thing{a = 1}
	ASSERT(T == same)
	ASSERT(T == reordered)
	ASSERT(T != types[2])
	ASSERT(empty == /obj/thing)
	ASSERT(default_value != /obj/thing)

	var/list/assoc = list()
	assoc[T] = "found"
	ASSERT(assoc[same] == "found")

	var/obj/thing/O = new T
	ASSERT(O.type == /obj/thing)
	ASSERT(istype(O, /obj/thing))
	ASSERT(O.a == 5)
	ASSERT(O.b == "y")
	ASSERT(initial(O.a) == 1)

	var/obj/thing/O2 = new T
	ASSERT(O != O2)

	var/U = types[2]
	var/obj/thing/P = new U
	ASSERT(P.a == 7)
	ASSERT(P.b == "x")

	var/W = /obj/thing{L = list(1)}
	var/obj/thing/Q1 = new W
	var/obj/thing/Q2 = new W
	ASSERT(Q1.L[1] == 1)
	ASSERT(Q1.seen_in_new == 1)
	ASSERT(Q1.L != Q2.L)

	var/obj/thing/inline = new /obj/thing{a = 9; L = list(2)}
	ASSERT(inline.a == 9)
	ASSERT(inline.seen_in_new == 2)

	var/obj/holder/H = new
	var/obj/thing/from_type_var = new H.held
	ASSERT(from_type_var.a == 3)
	var/obj/thing/from_global = new global_held
	ASSERT(from_global.a == 4)

	var/savefile/S = new
	S["d"] << new /datum/saved{a = 5}
	var/datum/saved/D
	S["d"] >> D
	ASSERT(D.type == /datum/saved)
	ASSERT(D.a == 5)

	var/datum/special/before = new
	var/X = /datum/special{shared = 2}
	ASSERT(before.shared == 1)
	var/datum/special/after = new X
	ASSERT(after.shared == 2)
	before.shared = 7
	new X
	ASSERT(before.shared == 2)

	var/datum/special/F = new /datum/special{locked = 2}
	ASSERT(F.locked == 2)

	var/datum/special/tagged = new /datum/special{tag = "modified_type_tag"}
	ASSERT(tagged.tag == "modified_type_tag")
	ASSERT(locate("modified_type_tag") == tagged)

	var/caught = FALSE
	var/value
	try
		value = T:a
	catch
		caught = TRUE
	ASSERT(caught)
	ASSERT(isnull(value))
