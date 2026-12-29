/obj/modified_type_thing

/datum/unit_test/modified_type_atom_vars/RunTest()
	var/T = /obj/modified_type_thing{x = 3; name = "renamed"; icon_state = "st"; density = 1}
	var/obj/modified_type_thing/O = new T
	ASSERT(O.name == "renamed")
	ASSERT(O.icon_state == "st")
	ASSERT(O.density == 1)
	ASSERT(O.x == 0)
	ASSERT(isnull(O.loc))