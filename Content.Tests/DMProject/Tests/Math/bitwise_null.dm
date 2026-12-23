/proc/RunTest()
	var/list/values = list(-1, 1e10, -1.#INF, 5.5)
	var/n = null
	ASSERT((values[4] | n) == 5.5)
	ASSERT((values[2] | n) == 1e10)
	ASSERT((values[4] ^ n) == 5.5)
	ASSERT((n ^ values[4]) == 5.5)
	ASSERT((values[1] << n) == 16777215)
	ASSERT((values[1] >> n) == 16777215)
	ASSERT((values[3] << n) == 1)
	ASSERT((values[4] >> n) == 5)

	var/shifted = values[1]
	shifted <<= n
	ASSERT(shifted == 16777215)
	shifted = values[1]
	shifted >>= n
	ASSERT(shifted == 16777215)
	var/combined = values[4]
	combined |= n
	ASSERT(combined == 5.5)
