/proc/RunTest()
	ASSERT(!fexists("fake/path.abc"))
	ASSERT(!fexists("/notarealdir/"))
#ifdef OPENDREAM
	ASSERT(fexists("fexists.dm"))
	ASSERT(fexists("../Builtins/"))
#else
	// Different CWD during parity testing
	ASSERT(fexists("environment.dmb"))
	ASSERT(fexists("./Tests/"))
#endif
	return