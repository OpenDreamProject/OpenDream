// COMPILE ERROR OD0501
/datum/thing
	var/const/c = 1

/proc/RunTest()
	var/T = /datum/thing{c = 2}
	return T
