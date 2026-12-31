/datum/instance_vars_parent
	var/v1 = 1
	var/v2 = 2
	var/v3 = 3
	var/v4 = 4
	var/v5 = 5
	var/v6 = 6
	var/v7 = 7
	var/v8 = 8
	var/v9 = 9
	var/v10 = 10

/datum/instance_vars_parent/instance_vars_child
	v2 = 20
	v9 = 90

/proc/RunTest()
	var/datum/instance_vars_parent/instance_vars_child/first = new
	var/datum/instance_vars_parent/instance_vars_child/second = new
	ASSERT(first.v1 == 1)
	ASSERT(first.v2 == 20)
	first.v1 = 100
	first.v3 = 300
	first.v5 = 500
	first.v7 = 700
	first.v9 = 900
	first.v2 = 200
	first.v4 = 400
	first.v6 = 600
	first.v8 = 800
	first.vars["v10"] = 1000
	first.v1 = 101
	ASSERT(first.v1 == 101)
	ASSERT(first.v2 == 200)
	ASSERT(first.v5 == 500)
	ASSERT(first.v9 == 900)
	ASSERT(first.v10 == 1000)
	ASSERT(first.vars["v8"] == 800)
	ASSERT(initial(first.v1) == 1)
	ASSERT(initial(first.v2) == 20)
	ASSERT(initial(first.v9) == 90)
	ASSERT(second.v1 == 1)
	ASSERT(second.v2 == 20)
	ASSERT(second.v10 == 10)
	second.v10 = null
	ASSERT(isnull(second.v10))
	ASSERT(first.v10 == 1000)
