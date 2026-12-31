/proc/RunTest()
	var/list/values = list(-1, -2, 0.5)
	var/message
	try
		message = sqrt(values[1])
	catch(var/exception/root)
		message = root.name
	ASSERT(message == "illegal: sqrt(-1.000000)")
	try
		message = values[2] ** values[3]
	catch(var/exception/power)
		message = power.name
	ASSERT(message == "illegal: pow(-2.000000,0.500000)")
