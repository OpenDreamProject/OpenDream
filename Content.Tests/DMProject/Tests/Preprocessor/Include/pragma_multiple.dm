#ifdef OPENDREAM
#pragma FileAlreadyIncluded error
#endif

#define MULTIPLE_INCLUDE_NAME first
#include "test_module/multiple_include_module.dm"
#undef MULTIPLE_INCLUDE_NAME
#define MULTIPLE_INCLUDE_NAME second
#include "test_module/multiple_include_module.dm"
#undef MULTIPLE_INCLUDE_NAME

/proc/RunTest()
	ASSERT(ispath(/datum/multiple_include/first))
	ASSERT(ispath(/datum/multiple_include/second))
