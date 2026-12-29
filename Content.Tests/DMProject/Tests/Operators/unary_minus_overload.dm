//# issue 1854

/datum/negatable/var/expected = 7

/datum/negatable/proc/operator-()
	if (args.len == 0)
		return -expected
	return expected - args[1]

/proc/RunTest()
	var/datum/negatable/operand = new
	var/datum/plain = new
	var/number = 9

	ASSERT(-operand == -7)
	ASSERT(operand - 2 == 5)
	ASSERT(-number == -9)
	ASSERT(-plain == 0)
