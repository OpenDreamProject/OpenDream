#if fexists("fexists_pass.dm")
#warn "yay!"
#else
#error "it doesn't exist"
#endif

#if fexists("../Preprocessor/")
#warn "yay directory!"
#else
#error "directory doesn't exist"
#endif

/proc/RunTest()
	return
