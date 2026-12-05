/proc/RunTest()
	ASSERT(!fexists("fake/path.abc"))
	ASSERT(!fexists("/notarealdir/"))
#ifdef PARITY_TESTING
	// Different CWD
	ASSERT(fexists("environment.dmb"))
	ASSERT(fexists("../Tests/"))
#else
	ASSERT(fexists("fexists.dm"))
	ASSERT(fexists("../Builtins/"))
#endif
	return