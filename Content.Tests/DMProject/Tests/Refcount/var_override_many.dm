#include "_helpers.dm"
/datum/many_var_holder
	var/slot1
	var/slot2
	var/slot3
	var/slot4
	var/slot5
	var/slot6
	var/slot7
	var/slot8
	var/slot9
	var/slot10
	var/slot11
	var/slot12
	var/slot13
	var/slot14
	var/slot15
	var/slot16
	var/slot17
	var/slot18
	var/slot19
	var/slot20

/proc/RunTest()
	var/datum/D = new
	var/datum/E = new
	var/datum/many_var_holder/holder = new
	holder.slot1 = D
	holder.slot2 = D
	holder.slot3 = D
	holder.slot4 = D
	holder.slot5 = D
	holder.slot6 = D
	holder.slot7 = D
	holder.slot8 = D
	holder.slot9 = D
	holder.slot10 = D
	holder.slot11 = D
	holder.slot12 = D
	holder.slot13 = D
	holder.slot14 = D
	holder.slot15 = D
	holder.slot16 = D
	holder.slot17 = D
	holder.slot18 = D
	holder.slot19 = D
	holder.slot20 = D
	BYOND_POP_CACHE
	ASSERT(refcount(D) == 21)
	holder.slot20 = E
	holder.slot1 = E
	BYOND_POP_CACHE
	ASSERT(refcount(D) == 19)
	ASSERT(refcount(E) == 3)
	del(holder)
	BYOND_POP_CACHE
	ASSERT(refcount(D) == 1)
	ASSERT(refcount(E) == 1)
