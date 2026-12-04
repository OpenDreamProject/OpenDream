/proc/RunTest()
	ASSERT(!fexists("fake/path.abc"))
	ASSERT(!fexists("/notarealdir/"))
	ASSERT(fexists("fexists.dm"))
	ASSERT(fexists("../Builtins/"))
	return