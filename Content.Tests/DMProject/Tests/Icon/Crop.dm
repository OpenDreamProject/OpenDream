
/proc/make_icon()
	var/icon/I = icon('hanoi.dmi', "reddot")
	I.DrawBox("#0000ff", 1, 1, 32, 32)
	I.DrawBox("#ff0000", 5, 10)
	return I

/proc/RunTest()
	var/icon/I = make_icon()
	I.Crop(4, 8, 10, 11)
	ASSERT(I.Width() == 7)
	ASSERT(I.Height() == 4)
	ASSERT(I.GetPixel(2, 3) == "#ff0000")
	ASSERT(I.GetPixel(1, 1) == "#0000ff")

	// Corners in the opposite order
	I = make_icon()
	I.Crop(10, 11, 4, 8)
	ASSERT(I.Width() == 7)
	ASSERT(I.Height() == 4)
	ASSERT(I.GetPixel(2, 3) == "#ff0000")

	// Going past the edges adds transparent pixels
	I = make_icon()
	I.Crop(-1, 0, 33, 34)
	ASSERT(I.Width() == 35)
	ASSERT(I.Height() == 35)
	ASSERT(I.GetPixel(7, 11) == "#ff0000")
	ASSERT(I.GetPixel(3, 2) == "#0000ff")
	ASSERT(I.GetPixel(2, 2) == null)
	ASSERT(I.GetPixel(3, 1) == null)
	ASSERT(I.GetPixel(35, 35) == null)

	// Drawing after cropping uses the new size
	I.Blend("#00ff00", ICON_ADD)
	ASSERT(I.GetPixel(7, 11) == "#ffff00")
