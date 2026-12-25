// | and |= on lists that aren't a plain /list

/obj/container

/proc/CheckArgs()
	var/list/L = args | list("b", "c")
	ASSERT(L ~= list("a", "b", "c"))

/proc/RunTest()
	var/obj/container/bag = new
	var/obj/container/other = new
	var/obj/container/first = new(bag)
	var/obj/container/second = new(other)

	// | makes a new list
	var/list/L = bag.contents | other.contents
	ASSERT(L ~= list(first, second))
	ASSERT(second.loc == other)
	L = bag.contents | second
	ASSERT(L ~= list(first, second))
	CheckArgs("a", "b")

	// |= changes the list itself, which moves things for contents
	bag.contents |= first
	ASSERT(bag.contents.len == 1)
	bag.contents |= second
	ASSERT(second.loc == bag)
	other.contents |= bag.contents
	ASSERT(first.loc == other && second.loc == other)
	ASSERT(bag.contents.len == 0)
