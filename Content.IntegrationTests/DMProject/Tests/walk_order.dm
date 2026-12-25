// Whatever is walking steps before the procs that wake on the same tick

/mob/walk_order
	var/list/order = list()

/mob/walk_order/Move(atom/NewLoc, Dir)
	order += "step"
	return FALSE

/datum/unit_test/walk_order/RunTest()
	var/mob/walk_order/M = new(locate(2, 2, 1))
	sleep(world.tick_lag)

	// Started before the walk's last delay
	walk(M, EAST, 1)
	sleep(3 * world.tick_lag)
	walk(M, 0)
	ASSERT(M.order.len == 3)

	// Started before the walk
	M.order.Cut()
	spawn(2 * world.tick_lag)
		M.order += "spawn"
	walk(M, EAST, 2)
	sleep(2 * world.tick_lag)
	walk(M, 0)
	ASSERT(M.order ~= list("step", "spawn"))

	del(M)
