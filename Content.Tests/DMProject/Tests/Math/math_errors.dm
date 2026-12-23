/proc/RunTest()
	var/list/values = list(-1, -2, 0.5, 1e10, -1.#INF, 1.#IND, 1.#INF, 3)
	ASSERT(values[2] ** values[8] == -8)
	ASSERT(isnan(log(values[6])))
	ASSERT(isnan(log(values[6], 3)))
	ASSERT(log(values[7], 65535) == 0)

	var/errors = 0
	try
		values[8] = sqrt(values[1])
	catch(var/exception/negative_root)
		errors++
	try
		values[8] = sqrt(values[5])
	catch(var/exception/infinite_root)
		errors++
	try
		values[8] = values[2] ** values[3]
	catch(var/exception/fractional_power)
		errors++
	try
		values[8] = values[1] ** values[4]
	catch(var/exception/huge_power)
		errors++
	ASSERT(errors == 4)
