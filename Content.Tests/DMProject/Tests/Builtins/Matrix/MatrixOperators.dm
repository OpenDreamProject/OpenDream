/proc/check(what, matrix/M, a, b, c, d, e, f)
	var/list/values = list(M.a, M.b, M.c, M.d, M.e, M.f)
	var/list/expected = list(a, b, c, d, e, f)
	for(var/i in 1 to 6)
		if(abs(values[i] - expected[i]) > 0.0001)
			CRASH("[what] gave [json_encode(values)] instead of [json_encode(expected)]")

/proc/A()
	return matrix(1, 2, 3, 4, 5, 6)

/matrix/with_var
	var/extra = 1

/proc/RunTest()
	var/matrix/B = matrix(7, 8, 9, 10, 11, 12)
	var/matrix/I = matrix(2, 1, 3, 1, 3, 4)

	// The right one is applied last, the same as with Multiply()
	var/matrix/M = A()
	check("A * B", M * B, 39, 54, 78, 54, 75, 108)
	check("A.Multiply(B)", A().Multiply(B), 39, 54, 78, 54, 75, 108)
	check("A / I", M / I, -0.2, 0.2, -0.4, 1.4, 1.6, 0.8)
	check("A * 2", M * 2, 2, 4, 6, 8, 10, 12)
	check("A / 2", M / 2, 0.5, 1, 1.5, 2, 2.5, 3)
	check("A after the operators", M, 1, 2, 3, 4, 5, 6)
	check("I / I", I / I, 1, 0, 0, 0, 1, 0)

	// The assignments change the matrix itself
	var/matrix/same = M
	M *= B
	ASSERT(M == same)
	check("A *= B", same, 39, 54, 78, 54, 75, 108)

	M = A()
	same = M
	M /= I
	ASSERT(M == same)
	check("A /= I", same, -0.2, 0.2, -0.4, 1.4, 1.6, 0.8)

	M = A()
	same = M
	M *= 2
	ASSERT(M == same)
	check("A *= 2", same, 2, 4, 6, 8, 10, 12)
	M /= 4
	ASSERT(M == same)
	check("A /= 4", same, 0.5, 1, 1.5, 2, 2.5, 3)

	check("B afterwards", B, 7, 8, 9, 10, 11, 12)
	check("I afterwards", I, 2, 1, 3, 1, 3, 4)

	// By itself
	M = A()
	M *= M
	check("A *= A", M, 9, 12, 18, 24, 33, 48)
	M = matrix(I)
	M /= M
	check("I /= I", M, 1, 0, 0, 0, 1, 0)

	// The matrix stays as it is when the division fails
	M = A()
	for(var/divisor in list(0, matrix(1, 2, 3, 2, 4, 5)))
		var/failed = 0
		try
			M /= divisor
		catch
			failed++
		try
			M = M / divisor
		catch
			failed++
		ASSERT(failed == 2)
		check("A after a failed division", M, 1, 2, 3, 4, 5, 6)

	// A subtype keeps its type and vars only when it's changed itself
	var/matrix/with_var/S = new(1, 2, 3, 4, 5, 6)
	S.extra = 7
	M = S * B
	ASSERT(M.type == /matrix)
	S *= B
	ASSERT(S.type == /matrix/with_var && S.extra == 7)
	check("S *= B", S, 39, 54, 78, 54, 75, 108)

	// Make something that was turned on its side narrower, and wider again
	M = matrix()
	M.Turn(90)
	M *= matrix().Scale(0.5, 1)
	check("turned, then narrower", M, 0, 0.5, 0, -1, 0, 0)
	M *= matrix().Scale(2, 1)
	check("turned, then wider again", M, 0, 1, 0, -1, 0, 0)
