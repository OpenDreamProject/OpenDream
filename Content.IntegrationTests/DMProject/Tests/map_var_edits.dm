// A map's edits to variables that the type sets when it's created, such as lists, replace the type's values.
// They're in place by the time New() runs. The objects are on map.dmm's (5, 5, 3).
/obj/map_var_edits
	var/id
	var/list/access = list("type")
	var/list/unedited = list("type")
	var/list/counted = list("type")
	var/list/seen_by_new

/obj/map_var_edits/New()
	seen_by_new = access

/obj/map_var_edits/child
	access = list("child")

/obj/map_var_edits/colored
	color = list(1,0,0, 0,1,0, 0,0,1)

/obj/map_var_edits/sparkly
	particles = new /particles

/turf/border/map_var_edits
	var/list/access = list("type")

/area/map_var_edits
	var/list/access = list("type")

/datum/unit_test/map_var_edits/RunTest()
	var/turf/border/map_var_edits/T = locate(5, 5, 3)
	var/area/map_var_edits/A = T.loc
	ASSERT(istype(T))
	ASSERT(istype(A))
	ASSERT(isnull(T.access))
	ASSERT(isnull(A.access))

	var/list/by_id = list()
	for(var/obj/map_var_edits/O in T)
		by_id[O.id] = O
		ASSERT(O.seen_by_new == O.access)
		ASSERT(O.unedited.len == 1 && O.unedited[1] == "type")
	ASSERT(by_id.len == 8)

	var/obj/map_var_edits/O = by_id["none"]
	ASSERT(O.access.len == 1 && O.access[1] == "child")
	O = by_id["null"]
	ASSERT(isnull(O.access))
	O = by_id["null on child"]
	ASSERT(isnull(O.access))
	O = by_id["text"]
	ASSERT(O.access == "map")
	O = by_id["color"]
	ASSERT(O.color == "#ff0000")
	O = by_id["particles"]
	ASSERT(isnull(O.particles))

	// Each object gets a list of its own
	O = by_id["list 1"]
	var/obj/map_var_edits/other = by_id["list 2"]
	ASSERT(O.access.len == 2 && O.access[1] == "map" && O.access[2] == "edit")
	O.access += "added"
	ASSERT(other.access.len == 2)

	// Nothing but the object holds on to it
	ASSERT(O.counted.len == 1 && O.counted[1] == "map")
	ASSERT(refcount(O.counted) == 1)
