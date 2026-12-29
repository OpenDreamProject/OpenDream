#if fexists("fake/path.abc")
#error "how could this exist"
#endif

#if fexists("/notarealdir/")
#error "how could this dir exist"
#endif

/proc/RunTest()
	return