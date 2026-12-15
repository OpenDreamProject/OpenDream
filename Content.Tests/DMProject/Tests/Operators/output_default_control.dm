//# issue 2751

/proc/RunTest()
	world << output("default control")
	world << output("explicit null control", null)
	world << output("named control", "output")
