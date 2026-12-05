// Appending a list to a special list (one using the base DreamList.OperatorAppend) adds every element,
// regardless of how long the destination list already is.
/proc/RunTest()
	var/obj/container = new
	var/obj/A = new
	var/obj/B = new
	var/obj/C = new

	// Destination shorter than the appended list
	container.contents += list(A, B, C)
	ASSERT(length(container.contents) == 3)

	// Destination longer than the appended list
	var/obj/D = new
	container.contents += list(D)
	ASSERT(length(container.contents) == 4)
	ASSERT(D in container.contents)
