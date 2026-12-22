using System.Runtime.CompilerServices;
using Robust.Shared.Maths;

namespace DMCompiler;

/// <summary>
/// A class containing operations used by both the compiler and the server.
/// Helps make sure things like sin() and cos() give the same result on both.
/// </summary>
public static class SharedOperations {
    private const double DegreesToRadians = Math.PI / 180;

    public static float Sin(float x) {
        double degrees = x % 360.0;
        if (degrees % 180.0 == 0)
            return 0;

        return (float)Math.Sin(degrees * DegreesToRadians);
    }

    public static float Cos(float x) {
        double degrees = x % 360.0;
        if ((degrees - 90.0) % 180.0 == 0)
            return 0;

        return (float)Math.Cos(degrees * DegreesToRadians);
    }

    public static float Tan(float x) {
        double degrees = x % 360.0;
        if (degrees % 180.0 == 0)
            return 0;
        if ((degrees - 90.0) % 180.0 == 0)
            return degrees is 90.0 or -270.0 ? float.PositiveInfinity : float.NegativeInfinity;

        double halfTurn = degrees % 180.0;
        if (halfTurn > 90.0)
            halfTurn -= 180.0;
        else if (halfTurn < -90.0)
            halfTurn += 180.0;

        if (Math.Abs(halfTurn) <= 45.0)
            return (float)Math.Tan(halfTurn * DegreesToRadians);

        // BYOND takes steep angles as the reciprocal of the complement's tangent, rounded to a float
        float complementTan = (float)Math.Tan((Math.CopySign(90.0, halfTurn) - halfTurn) * DegreesToRadians);
        return (float)(1.0 / complementTan);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ArcSin(float x) {
        return RadiansToDegrees((float)Math.Asin(x));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ArcCos(float x) {
        return RadiansToDegrees((float)Math.Acos(x));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ArcTan(float a) {
        return RadiansToDegrees((float)Math.Atan(a));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float ArcTan(float x, float y) {
        return RadiansToDegrees((float)Math.Atan2(y, x));
    }

    // BYOND's compiler folds inverse trig without rounding the radians to a float first
    public static float ArcSinConstant(float x) => (float)(Math.Asin(x) / DegreesToRadians);

    public static float ArcCosConstant(float x) => (float)(Math.Acos(x) / DegreesToRadians);

    public static float ArcTanConstant(float a) => (float)(Math.Atan(a) / DegreesToRadians);

    public static float ArcTanConstant(float x, float y) => (float)(Math.Atan2(y, x) / DegreesToRadians);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float RadiansToDegrees(float radians) {
        return (float)(radians / DegreesToRadians);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Sqrt(float a) {
        return MathF.Sqrt(a);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Log(float y) {
        return MathF.Log(y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Log(float y, float baseValue) {
        return MathF.Log(y) / MathF.Log(baseValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Abs(float a) {
        return MathF.Abs(a);
    }

    // The 24 low bits of a number as BYOND's bitwise operators see it, saturating at +/-(2^31 - 1)
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int BitValue(float value) {
        if (float.IsNaN(value))
            return 0;

        return (int)Math.Clamp(value, -int.MaxValue, (double)int.MaxValue) & 0xFFFFFF;
    }

    public static int BitShiftLeft(float value, float count) {
        if (!TryGetShiftCount(value, count, out var bits, out var shift))
            return bits;

        return (bits << shift) & 0xFFFFFF;
    }

    public static int BitShiftRight(float value, float count) {
        if (!TryGetShiftCount(value, count, out var bits, out var shift))
            return bits;

        return bits >> shift;
    }

    // False when the result is bits without a shift
    private static bool TryGetShiftCount(float value, float count, out int bits, out int shift) {
        shift = 0;
        if (float.IsNaN(count) || count >= 4294967296f) {
            bits = 0;
            return false;
        }

        bits = BitValue(value);
        if (count < 1)
            return false;

        shift = (int)((uint)count & 31);
        return true;
    }

    // A % B, which works on integers and is undefined when B is 0
    public static bool TryModulus(float a, float b, out float result) {
        int divisor = ModulusInteger(b);
        if (divisor == 0) {
            result = 0;
            return false;
        }

        result = divisor == -1 ? 0 : ModulusInteger(a) % divisor;
        return true;
    }

    private static int ModulusInteger(float value) {
        if (float.IsNaN(value))
            return int.MinValue;

        return (int)Math.Clamp(value, -int.MaxValue, (double)int.MaxValue);
    }

    // A ** B, which is undefined for a negative A unless B is a 32-bit integer
    public static bool TryPower(float a, float b, out float result) {
        if (a < 0 && !(MathF.Abs(b) < 2147483648f && b == MathF.Truncate(b))) {
            result = float.NaN;
            return false;
        }

        result = MathF.Pow(a, b);
        return true;
    }

    // round(A, B), which rounds halves up and is undefined when B is 0
    public static bool TryRound(float a, float b, out float result) {
        if (b == 0) {
            result = float.NaN;
            return false;
        }

        result = MathF.Floor(a / b + 0.5f) * b;
        return true;
    }

    public enum ColorSpace {
        RGB = 0,
        HSV = 1,
        HSL = 2
    }

    public static string ParseRgb((string? Name, float? Value)[] arguments) {
        string result;
        float? color1 = null;
        float? color2 = null;
        float? color3 = null;
        float? a = null;
        ColorSpace space = ColorSpace.RGB;

        int orderedIdx = -1;
        foreach (var (name, value) in arguments) {
            orderedIdx++;

            if (name == null) {
                switch (orderedIdx) {
                    case 0:
                        color1 = value;
                        break;
                    case 1:
                        color2 = value;
                        break;
                    case 2:
                        color3 = value;
                        break;
                    case 3:
                        a = value;
                        break;
                    case 4:
                        space = (ColorSpace?)value ?? ColorSpace.RGB;
                        break;
                }

                continue;
            }

            if (name.StartsWith("r", StringComparison.InvariantCultureIgnoreCase) && color1 is null) {
                color1 = value;
                space = ColorSpace.RGB;
            } else if (name.StartsWith("g", StringComparison.InvariantCultureIgnoreCase) && color2 is null) {
                color2 = value;
                space = ColorSpace.RGB;
            } else if (name.StartsWith("b", StringComparison.InvariantCultureIgnoreCase) && color3 is null) {
                color3 = value;
                space = ColorSpace.RGB;
            } else if (name.StartsWith("h", StringComparison.InvariantCultureIgnoreCase) && color1 is null) {
                color1 = value;
                space = ColorSpace.HSV;
            } else if (name.StartsWith("s", StringComparison.InvariantCultureIgnoreCase) && color2 is null) {
                color2 = value;
                space = ColorSpace.HSV;
            } else if (name.StartsWith("v", StringComparison.InvariantCultureIgnoreCase) && color3 is null) {
                color3 = value;
                space = ColorSpace.HSV;
            } else if (name.StartsWith("l", StringComparison.InvariantCultureIgnoreCase) && color3 is null) {
                color3 = value;
                space = ColorSpace.HSL;
            } else if (name.StartsWith("a", StringComparison.InvariantCultureIgnoreCase) && a is null)
                a = value;
            else if (name == "space" && space == default)
                space = (ColorSpace?)value ?? ColorSpace.RGB;
            else
                throw new Exception($"Invalid or double arg \"{name}\"");
        }

        color1 ??= 0;
        color2 ??= 0;
        color3 ??= 0;
        byte aValue = a is null ? (byte)255 : (byte)Math.Clamp((int)a, 0, 255);
        Color color;

        // BYOND treats an unknown numeric color space as RGB
        if (!Enum.IsDefined(space))
            space = ColorSpace.RGB;

        switch (space) {
            case ColorSpace.RGB: {
                byte r = (byte)Math.Clamp(color1.Value, 0, 255);
                byte g = (byte)Math.Clamp(color2.Value, 0, 255);
                byte b = (byte)Math.Clamp(color3.Value, 0, 255);

                color = new Color(r, g, b, aValue);
                break;
            }
            case ColorSpace.HSV: {
                // TODO: Going beyond the max defined in the docs returns a different value. Don't know why.
                float h = Math.Clamp(color1.Value, 0, 360) / 360f;
                float s = Math.Clamp(color2.Value, 0, 100) / 100f;
                float v = Math.Clamp(color3.Value, 0, 100) / 100f;

                color = Color.FromHsv(new(h, s, v, aValue / 255f));
                break;
            }
            case ColorSpace.HSL: {
                float h = Math.Clamp(color1.Value, 0, 360) / 360f;
                float s = Math.Clamp(color2.Value, 0, 100) / 100f;
                float l = Math.Clamp(color3.Value, 0, 100) / 100f;

                color = Color.FromHsl(new(h, s, l, aValue / 255f));
                break;
            }
            default:
                throw new Exception($"Unimplemented color space {space}");
        }

        // TODO: There is a difference between passing null and not passing a fourth arg at all
        if (a is null) {
            result = $"#{color.RByte:X2}{color.GByte:X2}{color.BByte:X2}".ToLower();
        } else {
            result = $"#{color.RByte:X2}{color.GByte:X2}{color.BByte:X2}{color.AByte:X2}".ToLower();
        }

        return result;
    }
}
