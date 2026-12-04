#if fexists("fake/path.abc")
#error "how could this exist"
#endif

#if fexists("/notarealdir/")
#error "how could this dir exist"
#endif

/proc/RunTest()
	ASSERT(!fexists("fake/path.abc"))
	ASSERT(!fexists("/notarealdir/"))
	return