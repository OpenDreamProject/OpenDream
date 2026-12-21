//# issue 2203

/proc/RunTest()
	var/vector/first = new(2, 6)
	var/vector/last = new(10, 14)
	ASSERT(first.len == 2)
	ASSERT(last.len == 2)
	var/vector/result = lerp(first, last, 0.25)
	ASSERT(result.len == 2)
	ASSERT(result.x == 4)
	ASSERT(result.y == 8)

	result = lerp(first, last, 0)
	result.x = 99
	ASSERT(first.x == 2)

	result = lerp(first, last, 1)
	result.y = 99
	ASSERT(last.y == 14)

	var/vector/first3d = vector(1, 2, 3)
	var/vector/last3d = vector(3, 6, 9)
	result = lerp(first3d, last3d, 1.5)
	ASSERT(result.len == 3)
	ASSERT(result.x == 4)
	ASSERT(result.y == 8)
	ASSERT(result.z == 12)
