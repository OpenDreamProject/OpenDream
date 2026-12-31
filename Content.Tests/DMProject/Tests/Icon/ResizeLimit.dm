
// BYOND errors for sizes over 4096x4096

/proc/scale_fails(width, height)
	var/icon/I = icon('hanoi.dmi', "reddot")
	try
		I.Scale(width, height)
	catch
		return I.Width() == 32 && I.Height() == 32
	return FALSE

/proc/crop_fails(x1, y1, x2, y2)
	var/icon/I = icon('hanoi.dmi', "reddot")
	try
		I.Crop(x1, y1, x2, y2)
	catch
		return I.Width() == 32 && I.Height() == 32
	return FALSE

/proc/RunTest()
	// 4096 pixels is the most in either direction
	ASSERT(scale_fails(4097, 1))
	ASSERT(scale_fails(1, 4097))
	ASSERT(crop_fails(1, 1, 4097, 1))
	ASSERT(crop_fails(1, 1, 1, 4097))

	var/icon/I = icon('hanoi.dmi', "reddot")
	I.Scale(4096, 1)
	ASSERT(I.Width() == 4096)
	I.Crop(1, 1, 1, 4096)
	ASSERT(I.Width() == 1)
	ASSERT(I.Height() == 4096)
