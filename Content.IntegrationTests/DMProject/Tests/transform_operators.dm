/datum/unit_test/transform_operators/proc/check(what, matrix/M, a, b, c, d, e, f)
	var/list/values = list(M.a, M.b, M.c, M.d, M.e, M.f)
	var/list/expected = list(a, b, c, d, e, f)
	for(var/i in 1 to 6)
		if(abs(values[i] - expected[i]) > 0.0001)
			CRASH("[what] gave [json_encode(values)] instead of [json_encode(expected)]")

/datum/unit_test/transform_operators/RunTest()
	var/matrix/A = matrix(1, 2, 3, 4, 5, 6)
	var/matrix/B = matrix(7, 8, 9, 10, 11, 12)

	// These change a matrix itself, and an atom's transform has to change with them
	for(var/atom/movable/thing as anything in list(new /obj, new /mob))
		thing.transform = A
		thing.transform *= B
		check("transform *= B", thing.transform, 39, 54, 78, 54, 75, 108)

		thing.transform = A
		thing.transform /= matrix(2, 1, 3, 1, 3, 4)
		check("transform /= I", thing.transform, -0.2, 0.2, -0.4, 1.4, 1.6, 0.8)

		thing.transform = A
		thing.transform *= 2
		check("transform *= 2", thing.transform, 2, 4, 6, 8, 10, 12)
		thing.transform /= 4
		check("transform /= 4", thing.transform, 0.5, 1, 1.5, 2, 2.5, 3)

	var/image/I = image(null)
	I.transform = A
	I.transform *= B
	check("image transform *= B", I.transform, 39, 54, 78, 54, 75, 108)
	I.transform = matrix(1, 2, 3, 4, 5, 6)
	I.transform /= matrix(2, 1, 3, 1, 3, 4)
	check("image transform /= I", I.transform, -0.2, 0.2, -0.4, 1.4, 1.6, 0.8)

	// A matrix that was read from an atom, or given to it, is a copy
	var/obj/O = new
	O.transform = A
	var/matrix/M = O.transform
	M *= B
	A *= B
	check("transform after its copies changed", O.transform, 1, 2, 3, 4, 5, 6)
