namespace GpuFractals.Core;

/// <summary>
/// A fixed point type with 8 bits before the fixed decimal points
/// and 56 bits after
/// </summary>
public readonly struct FixedPoint8_56 : IComparable<FixedPoint8_56>, IEquatable<FixedPoint8_56>
{
    /// <summary>
    /// Whole number bits
    /// </summary>
    public const int WHOLE_BITS = 8;
    /// <summary>
    /// Decimal bits.
    /// </summary>
    public const int DECIMAL_BITS = 64 - WHOLE_BITS;

    public const double SCALING_FACTOR = 1UL << DECIMAL_BITS;

    private const int WORD_BITS = BigInt64.BITS_PER_NUM;

    public FixedPoint8_56(uint i)
    {
        Num = new BigInt64(i) << DECIMAL_BITS;
    }

    public FixedPoint8_56(int i)
    {
        Num = new BigInt64(i) << DECIMAL_BITS;
    }

    public FixedPoint8_56(float f) : this((double)f)
    {
    }

    public FixedPoint8_56(double f)
    {
        ulong scaled = (ulong)Math.Round(Math.Abs(f) * SCALING_FACTOR);
        int sign = f >= 0 ? 1 : -1;
        Num = new BigInt64(sign, [
            (uint)(scaled >> WORD_BITS),
            (uint)scaled
        ]);
    }


    public FixedPoint8_56(decimal f)
    {
        ulong scaled = (ulong)decimal.Round(decimal.Abs(f) * (decimal)SCALING_FACTOR);
        int sign = f >= 0 ? 1 : -1;
        Num = new BigInt64(sign, [
            (uint)(scaled >> WORD_BITS),
            (uint)scaled
        ]);
    }

    public FixedPoint8_56(BigInt64 num)
    {
        Num = num;
    }

    public FixedPoint8_56 Add(FixedPoint8_56 right)
    {
        return new FixedPoint8_56(Num + right.Num);
    }

    public FixedPoint8_56 Subtract(FixedPoint8_56 right)
    {
        return new FixedPoint8_56(Num - right.Num);
    }

    public FixedPoint8_56 Multiply(FixedPoint8_56 right)
    {
        var result = BigInt64.MulWithCarry(Num, right.Num);
        var hi = result.carry << WHOLE_BITS;
        var lo = result.product >> DECIMAL_BITS;
        return new FixedPoint8_56(hi | lo);
    }

    public FixedPoint8_56 Divide(FixedPoint8_56 right)
    {
        // var (quotient, remainder) = Num.DivRem(right.Num);
        // quotient <<= DECIMAL_BITS;

        // // How to factor in the remainder? Update the dividend until
        // while (remainder.GetMagnitude() > 0)
        // {
        //     int log = BitOperations.Log2(right.Num.GetMagnitude());
        //     int shift = Math.Clamp(log, 0, DECIMAL_BITS);
        //     // int shift = DECIMAL_BITS;
        //     var shiftedDivisor = right.Num >> shift;
        //     if (shiftedDivisor.CompareMagnitudes(lo) > 0 && remainder.CompareMagnitudes(lo) > 0)
        //     {
        //         var (q, r) = remainder.DivRem(shiftedDivisor);

        //         quotient += q << (DECIMAL_BITS - shift);
        //         remainder = r >> ();
        //     }
        // }


        // return new FixedPoint8_56(quotient);

        return new FixedPoint8_56(ToDecimal() / right.ToDecimal());
    }

    public FixedPoint8_56 Negate()
    {
        return new FixedPoint8_56(-Num);
    }

    public float ToFloat()
    {
        float hi = Num.Nums[0];
        float lo = Num.Nums[1];
        float scaleUp = 4294967296.0f;
        float scaleDown = (float)SCALING_FACTOR;
        float result = Num.Sign * ((hi * scaleUp) + lo) / scaleDown;

        return result;
    }

    public override string ToString()
    {
        return ToDecimal().ToString();
    }

    public decimal ToDecimal()
    {
        BigInt64 wholePart = Num >> DECIMAL_BITS;
        BigInt64 decimalPart = (Num << WHOLE_BITS) >> WHOLE_BITS;

        decimal decimalVal = (decimalPart.GetMagnitude() / (decimal)SCALING_FACTOR + wholePart.GetMagnitude()) * Num.Sign;

        return decimalVal;
    }

    public int CompareTo(FixedPoint8_56 other)
    {
        return Num.CompareTo(other.Num);
    }

    public bool Equals(FixedPoint8_56 other)
    {
        return CompareTo(other) == 0;
    }

    public override bool Equals(object? obj)
    {
        return obj is FixedPoint8_56 point && Equals(point);
    }

    public static bool operator ==(FixedPoint8_56 left, FixedPoint8_56 right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(FixedPoint8_56 left, FixedPoint8_56 right)
    {
        return !(left == right);
    }

    public static FixedPoint8_56 operator +(FixedPoint8_56 left, FixedPoint8_56 right)
    {
        return left.Add(right);
    }

    public static FixedPoint8_56 operator -(FixedPoint8_56 num)
    {
        return num.Negate();
    }

    public static FixedPoint8_56 operator -(FixedPoint8_56 left, FixedPoint8_56 right)
    {
        return left.Subtract(right);
    }

    public static FixedPoint8_56 operator *(FixedPoint8_56 left, FixedPoint8_56 right)
    {
        return left.Multiply(right);
    }
    public static FixedPoint8_56 operator /(FixedPoint8_56 left, FixedPoint8_56 right)
    {
        return left.Divide(right);
    }


    public override int GetHashCode()
    {
        return Num.GetHashCode();
    }

    public FixedPoint8_56 Abs()
    {
        return new FixedPoint8_56(new BigInt64(1, Num.Nums));
    }

    public readonly BigInt64 Num;
}
