/proc/RunTest()
	var/list/values = list(1e10, -3.4e38, -1, -1.#INF, 1.#IND)
	ASSERT((values[1] & 1) == 1)
	ASSERT((values[1] | 1) == 16777215)
	ASSERT((values[2] | 0.1) == 1)
	ASSERT((values[3] & values[3]) == 16777215)
	ASSERT((values[3] ^ 3) == 16777212)
	ASSERT(~values[4] == 16777214)
	ASSERT(~values[5] == 16777215)

	var/masked = -1
	masked &= 7
	ASSERT(masked == 7)
	var/combined = -8
	combined |= 1
	ASSERT(combined == 16777209)

	ASSERT((1e10 & 1) == 1)
	ASSERT((-1 | 0) == 16777215)
