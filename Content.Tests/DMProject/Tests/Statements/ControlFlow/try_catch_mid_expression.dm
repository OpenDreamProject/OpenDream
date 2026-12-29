// A runtime error halfway through an expression is caught, wherever in the expression it comes from

/datum/thing
	var/name = "thing"

/proc/Join(a, b, c)
	return "[a][b][c]"

/proc/JoinName(a, datum/thing/thing)
	return Join(a, 2, thing.name)

/proc/RunTest()
	var/datum/thing/missing
	var/list/results = list()

	// In an argument
	try
		results += Join(1, 2, missing.name)
	catch
		results += "argument"

	// In a proc called by an argument
	try
		results += Join(1, 2, JoinName(3, missing))
	catch
		results += "callee"

	// In a catch inside of another try
	try
		try
			results += Join(1, 2, missing.name)
		catch
			results += "inner"
			results += Join(1, 2, missing.name)
	catch
		results += "outer"

	ASSERT(results ~= list("argument", "callee", "inner", "outer"))
