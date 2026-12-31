/proc/RunTest()
	ASSERT("[-1.#IND]" == "nan")
	ASSERT("[-(1.#IND)]" == "-nan")
	ASSERT("[1.#IND]" == "nan")
