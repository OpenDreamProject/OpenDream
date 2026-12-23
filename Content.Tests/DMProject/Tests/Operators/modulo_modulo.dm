/proc/RunTest()
	ASSERT(5.89254 %% 2.3462 == 1.20014)
	var/A = 5.89254
	A %%= 2.3462
	ASSERT(A == 1.20014)
