/proc/RunTest()
	var/list/values = list(1.#IND, 1.#INF, -1.#INF, 0.5, 0, -2569609472, 1.5)
	ASSERT(5 % values[1] == 5)
	ASSERT(values[1] % 5 == -3)
	ASSERT(values[2] % 7 == 1)
	ASSERT(values[3] % 7 == -1)
	ASSERT(values[6] % -1 == 0)
	ASSERT(-7.9 % 2.9 == -1)

	ASSERT(values[7] %% values[2] == 1.5)
	ASSERT(-7 %% 2 == -1)
	ASSERT(7 %% -2 == 1)

	var/errors = 0
	try
		values[1] = 5 % values[4]
	catch(var/exception/integer_zero)
		errors++
	try
		values[1] = 5 %% values[5]
	catch(var/exception/float_zero)
		errors++
	ASSERT(errors == 2)
