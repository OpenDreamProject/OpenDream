#if fexists("fake/path.abc")
#error "how could this exist"
#endif

/proc/RunTest()
	ASSERT(!fexists("fake/path.abc"))
	return