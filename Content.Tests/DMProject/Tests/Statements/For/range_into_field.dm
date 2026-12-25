// A range loop that counts in a datum's var leaves nothing behind when it ends

/datum/counter
	var/count

/proc/RunTest()
	var/datum/counter/C = new

	for (var/i in 1 to 200)
		for (C.count in 1 to 2)
			continue

	ASSERT(C.count == 2)
