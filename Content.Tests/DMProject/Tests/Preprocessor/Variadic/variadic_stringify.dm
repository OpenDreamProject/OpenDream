//# issue 2161

#define STRINGIFY(code...) #code
#define STRINGIFY_REST(first, rest...) #rest

/proc/RunTest()
	var/one = STRINGIFY(var/i = 5)
	ASSERT(one == "var/i = 5")

	var/several = STRINGIFY(1,2,3)
	ASSERT(several == "1,2,3")

	var/others = STRINGIFY_REST(1,2,3)
	ASSERT(others == "2,3")

	var/empty = STRINGIFY()
	ASSERT(empty == "")

	var/missing = STRINGIFY_REST(1)
	ASSERT(missing == "")
