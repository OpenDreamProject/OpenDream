#include "_helpers.dm"
/datum/var_holder
	var/held
	var/other

/proc/RunTest()
	var/datum/D = new
	var/datum/E = new
	var/datum/var_holder/holder = new

	holder.held = D
	holder.other = D
	BYOND_POP_CACHE
	ASSERT(refcount(D) == 3)

	holder.held = E
	BYOND_POP_CACHE
	ASSERT(refcount(D) == 2)
	ASSERT(refcount(E) == 2)

	del(holder)
	BYOND_POP_CACHE
	ASSERT(refcount(D) == 1)
	ASSERT(refcount(E) == 1)
