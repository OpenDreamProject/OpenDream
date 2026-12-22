/proc/RunTest()
	var/list/values = list(1, 2, -2.5, -1, 2.5, 0)
	ASSERT(round(values[1], values[2]) == 2)
	ASSERT(round(values[3], values[4]) == -3)
	ASSERT(round(values[5], 1) == 3)
	ASSERT(round(values[3], 1) == -2)

	var/errors = 0
	try
		values[1] = round(5, values[6])
	catch(var/exception/zero)
		errors++
	ASSERT(errors == 1)
