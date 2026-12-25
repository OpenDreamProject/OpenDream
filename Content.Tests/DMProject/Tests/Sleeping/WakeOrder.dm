// sleep()s and spawn()s that end on the same tick run in the order they were started

/var/list/wake_order = list()

/proc/wake_by_sleep(name, first, second)
	set waitfor = FALSE
	if (first)
		sleep(first * world.tick_lag)
	sleep(second * world.tick_lag)
	wake_order += name

/proc/wake_by_spawn(name, first, second)
	set waitfor = FALSE
	if (first)
		sleep(first * world.tick_lag)
	spawn(second * world.tick_lag)
		wake_order += name

/proc/wake_twice(name, use_spawn)
	set waitfor = FALSE
	sleep(world.tick_lag)
	wake_order += name
	if (use_spawn)
		spawn(0)
			wake_order += "[name]+"
	else
		sleep(0)
		wake_order += "[name]+"

/proc/wait_for_wakes(count)
	var/waited = 0
	while (wake_order.len < count && waited < 1000)
		sleep(world.tick_lag)
		waited++
	. = jointext(wake_order, ",")
	wake_order.Cut()

/proc/RunTest()
	for (var/i in 1 to 12)
		wake_by_sleep("[i]", 0, 3)
	ASSERT(wait_for_wakes(12) == "1,2,3,4,5,6,7,8,9,10,11,12")

	for (var/i in 1 to 5)
		wake_by_sleep("s[i]", 0, 3)
		wake_by_spawn("p[i]", 0, 3)
	ASSERT(wait_for_wakes(10) == "s1,p1,s2,p2,s3,p3,s4,p4,s5,p5")

	// All end on the same tick, but their last delay starts on tick 1, 2 or 3
	for (var/i in 1 to 8)
		if (i % 2)
			wake_by_sleep("s[i]", i % 3 + 1, 5 - i % 3)
		else
			wake_by_spawn("p[i]", i % 3 + 1, 5 - i % 3)
	ASSERT(wait_for_wakes(8) == "s3,p6,s1,p4,s7,p2,s5,p8")

	// Delays of 0 run later in the same tick, in the order they were made
	for (var/i in 1 to 3)
		wake_twice("s[i]", FALSE)
		wake_twice("p[i]", TRUE)
	ASSERT(wait_for_wakes(12) == "s1,p1,s2,p2,s3,p3,s1+,p1+,s2+,p2+,s3+,p3+")
