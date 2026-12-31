
/proc/make_icon()
	var/icon/I = icon('hanoi.dmi', "reddot")
	I.DrawBox(null, 1, 1, 32, 32)
	I.Crop(1, 1, 2, 2)
	I.DrawBox("#ff0000", 1, 1)
	I.DrawBox("#00ff00", 2, 1)
	I.DrawBox("#0000ff", 1, 2)
	return I

/proc/check(icon/I, list/rows)
	ASSERT(I.Height() == rows.len)
	for(var/y in 1 to rows.len)
		var/list/row = rows[rows.len - y + 1]
		ASSERT(I.Width() == row.len)
		for(var/x in 1 to row.len)
			if(I.GetPixel(x, y) != row[x])
				CRASH("Expected [row[x] || "null"] at [x],[y] but got [I.GetPixel(x, y) || "null"]")

/proc/RunTest()
	var/icon/I = make_icon()
	check(I, list(
		list("#0000ff", null),
		list("#ff0000", "#00ff00")))

	// Pixels are repeated when making it bigger
	I.Scale(4, 3)
	check(I, list(
		list("#0000ff", "#0000ff", null, null),
		list("#0000ff", "#0000ff", null, null),
		list("#ff0000", "#ff0000", "#00ff00", "#00ff00")))

	// And averaged when making it smaller. Fully transparent pixels only affect the alpha.
	I = make_icon()
	I.Scale(1, 2)
	check(I, list(
		list("#0000ff7f"),
		list("#7f7f00")))

	// It can still be changed afterwards
	I = make_icon()
	I.Scale(4, 4)
	I.Blend("#101010", ICON_ADD)
	I.DrawBox("#ffffff", 4, 4)
	ASSERT(I.GetPixel(1, 1) == "#ff1010")
	ASSERT(I.GetPixel(3, 3) == null)
	ASSERT(I.GetPixel(4, 4) == "#ffffff")
