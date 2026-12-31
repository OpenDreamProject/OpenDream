/proc/RunTest()
	var/list/values = list(0, 1.#INF, 1.#IND)
	var/computed = values[1] * values[2]
	var/arithmetic_nan = world.system_type == MS_WINDOWS ? "-nan(ind)" : "-nan"
	ASSERT("[computed]" == arithmetic_nan)
	ASSERT("[-computed]" == "nan")
	ASSERT("[computed * -1]" == arithmetic_nan)
	ASSERT("[abs(computed)]" == "nan")
	ASSERT("[values[3]]" == "nan")
	ASSERT("[-values[3]]" == "-nan")
	ASSERT("[values[3] + 1]" == "nan")
