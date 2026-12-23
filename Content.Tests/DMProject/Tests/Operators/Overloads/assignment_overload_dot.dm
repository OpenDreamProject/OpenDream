/counter
	var/total = 0

/counter/proc/operator+=(x)
	total += x

/counter/proc/operator-=(x)
	total -= x

/counter/proc/operator*=(x)
	total *= x

/proc/RunTest()
	var/counter/C = new
	var/counter/original = C

	C += 5
	ASSERT(C == original)
	ASSERT(C.total == 5)

	C -= 2
	ASSERT(C == original)
	ASSERT(C.total == 3)

	C *= 4
	ASSERT(C == original)
	ASSERT(C.total == 12)
