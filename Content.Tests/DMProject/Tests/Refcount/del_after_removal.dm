// A datum's Del() runs once the list or global that held it no longer does, and can take the datum out of the list again.
// Vars that hold a deleted list are null by then.

#define CHECK_DELETED(expected, action) \
	if (events != expected) \
		CRASH("[action] deleted \"[events]\", not \"[expected]\""); \
	events = ""

var/global/list/L
var/global/alist/A
var/global/datum/item/G
var/global/events = ""
var/global/deleting_list = FALSE

/datum/item
	var/id

/datum/item/New(id)
	src.id = id

/datum/item/Del()
	events += "[id] "
	if (G == src)
		events += "(still in the global) "
	for (var/key in L)
		if (key == src || L[key] == src)
			events += "(still in the list) "
	for (var/key in A)
		if (key == src || A[key] == src)
			events += "(still in the alist) "
	if (deleting_list && (L || A))
		events += "(deleted list not null) "
	if (L)
		L -= src
	if (A)
		A -= src
	..()

/proc/RunTest()
	L = list("a", new /datum/item("old"), "c")
	L[2] = "new"
	CHECK_DELETED("old ", "Setting an element")
	ASSERT(jointext(L, " ") == "a new c")

	L = list("key" = new /datum/item("old"))
	L["key"] = "new"
	CHECK_DELETED("old ", "Setting an associated value")

	L = list("key" = new /datum/item("old"))
	L += list("key" = "new")
	CHECK_DELETED("old ", "Adding a list with the same key")

	L = list("a", "key" = new /datum/item("value"), "c")
	L -= "key"
	CHECK_DELETED("value ", "Removing a key")

	L = list("a", new /datum/item("first"), new /datum/item("last"), "d")
	L.Cut(2, 4)
	CHECK_DELETED("last first ", "Cut(2, 4)")
	ASSERT(jointext(L, " ") == "a d")

	L = list("key" = new /datum/item("value"), new /datum/item("element"))
	L.Cut()
	CHECK_DELETED("value element ", "Cut()")
	ASSERT(L.len == 0)

	L = list("a", new /datum/item("first"), new /datum/item("last"))
	L.len = 1
	CHECK_DELETED("last first ", "Setting len")
	ASSERT(jointext(L, " ") == "a")

	L = list(new /datum/item("first"), new /datum/item("last"))
	deleting_list = TRUE
	del(L)
	deleting_list = FALSE
	CHECK_DELETED("last first ", "Deleting a list")

	A = alist("key" = new /datum/item("old"))
	A["key"] = "new"
	CHECK_DELETED("old ", "Setting an alist value")

	A = alist("key" = new /datum/item("value"))
	A.Cut()
	CHECK_DELETED("value ", "Cut() on an alist")

	A = alist("key" = new /datum/item("value"))
	deleting_list = TRUE
	del(A)
	deleting_list = FALSE
	CHECK_DELETED("value ", "Deleting an alist")

	G = new /datum/item("old")
	G = null
	CHECK_DELETED("old ", "Setting a global")
