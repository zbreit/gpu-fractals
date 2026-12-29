using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;

namespace GpuFractals;

/// <summary>
/// A big integer class with a fixed number of bytes.
/// NOTE: There already exists a <see cref="Int128" /> class.
/// This manual implementation is useful for testing the equivalent shader code, however.
/// </summary>
public readonly struct BigInt128 : IComparable<BigInt128>, IEquatable<BigInt128>
{
	public static readonly BigInt128 MaxValue = new(1, [uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue]);
	public static readonly BigInt128 MinValue = -MaxValue;

	public BigInt128(uint num)
	{
		_nums = [0u, 0u, 0u, num];
		_sign = 1;
	}

	public BigInt128(int num)
	{
		if (num >= 0)
		{
			_nums = [0, 0, 0, (uint)num];
			_sign = 1;
		}
		else
		{
			_nums = [0, 0, 0, (uint)-num];
			_sign = -1;
		}
	}

	public BigInt128(int sign, ImmutableArray<uint> nums)
	{
		Debug.Assert(Math.Abs(sign) == 1);
		Debug.Assert(nums.Length == LENGTH);

		_sign = sign;
		_nums = nums;
	}

	public BigInt128(BigInt128 other)
	{
		this = other;
	}

	public readonly BigInt128 Negate()
	{
		return new BigInt128(-_sign, _nums);
	}

	public readonly BigInt128 Add(BigInt128 right)
	{
		switch (_sign.CompareTo(right._sign))
		{
			case > 0:
				return Subtract(right.Negate());
			case < 0:
				return right.Subtract(Negate());
		}

		var builder = ImmutableArray.CreateBuilder<uint>(LENGTH);

		uint carry = 0;
		for (int i = LENGTH - 1; i >= 0; i--)
		{
			var sum = _nums[i] + right._nums[i] + carry;
			carry = (sum < _nums[i] || sum < right._nums[i]) ? 1u : 0;
			builder.Add(sum);
		}

		builder.Reverse();

		return new BigInt128(_sign, builder.MoveToImmutable());
	}

	public BigInt128 Subtract(BigInt128 right)
	{
		switch (_sign.CompareTo(right._sign))
		{
			case > 0:
			case < 0:
				return Add(right.Negate());
		}

		// Subtracting away a larger magnitude number, so we have to flip the
		// direction of subtraction.
		if (CompareMagnitudes(right) < 0)
		{
			return right.Subtract(this).Negate();
		}

		var builder = ImmutableArray.CreateBuilder<uint>(LENGTH);

		// At this point, we know that the signs match and
		// magnitude(this) >= magnitude(right). We can safely subtract.
		uint borrow = 0;
		for (int i = LENGTH - 1; i >= 0; i--)
		{
			var result = _nums[i] - borrow - right._nums[i];

			// We have to borrow from the next digit if our result is ever larger than
			// the current minuend.
			borrow = (result > _nums[i]) ? 1u : 0;
			builder.Add(result);
		}

		Debug.Assert(borrow == 0);

		builder.Reverse();

		return new BigInt128(_sign, builder.MoveToImmutable());
	}

	public BigInt128 Multiply(BigInt128 right)
	{
		var builder = ImmutableArray.CreateBuilder<uint>(LENGTH);

		// At this point, we know that the signs match and
		// magnitude(this) >= magnitude(right). We can safely subtract.
		uint carry = 0;
		for (int i = LENGTH - 1; i >= 0; i--)
		{
			var (prod, new_carry) = MulWithCarry(_nums[i], right._nums[i]);
			builder.Add(prod + carry);
			carry = new_carry;
		}

		builder.Reverse();

		return new BigInt128(_sign * right._sign, builder.MoveToImmutable());
	}

	/// <summary>
	/// Right-shifts the number, preserving the sign.
	/// </summary>
	public BigInt128 RShift(int shift)
	{
		var (wholeShifts, partialShifts) = Math.DivRem(shift, BITS_PER_NUM);

		var builder = ImmutableArray.CreateBuilder<uint>(LENGTH);

		// Use a shift of BITS_PER_NUM does not 0 out a number in C#. Instead,
		// it modulos the shift amount by BITS_PER_NUM - 1. To fix it, we add
		// a mask.
		int carryShifts = BITS_PER_NUM - partialShifts;
		uint carryMask = ((1U << partialShifts) - 1) << carryShifts;

		uint carry = 0;
		for (int i = 0; i < LENGTH; i++)
		{
			if (i < wholeShifts)
			{
				builder.Add(0);
			}
			else
			{
				int src = i - wholeShifts;
				uint lo = _nums[src] >> partialShifts;
				builder.Add(carry | lo);

				carry = (_nums[src] << carryShifts) & carryMask;
			}
		}

		return new BigInt128(_sign, builder.MoveToImmutable());
	}

	/// <summary>
	/// Left-shifts the number, preserving the sign.
	/// </summary>
	public BigInt128 LShift(int shift)
	{
		var (wholeShifts, partialShifts) = Math.DivRem(shift, BITS_PER_NUM);

		var builder = ImmutableArray.CreateBuilder<uint>(LENGTH);

		// Use a shift of BITS_PER_NUM does not 0 out a number in C#. Instead,
		// it modulos the shift amount by BITS_PER_NUM - 1. To fix it, we add
		// a mask.
		int carryShifts = BITS_PER_NUM - partialShifts;
		uint carryMask = (1U << partialShifts) - 1;

		uint carry = 0;
		for (int i = LENGTH - 1; i >= 0; i--)
		{
			if (i + wholeShifts >= LENGTH)
			{
				builder.Add(0);
			}
			else
			{
				int src = i + wholeShifts;
				uint hi = _nums[src] << partialShifts;
				builder.Add(hi | carry);

				carry = (_nums[src] >> carryShifts) & carryMask;
			}
		}

		builder.Reverse();

		return new BigInt128(_sign, builder.MoveToImmutable());
	}

	public static BigInt128 operator +(BigInt128 left, BigInt128 right)
	{
		return left.Add(right);
	}

	public static BigInt128 operator -(BigInt128 num)
	{
		return num.Negate();
	}

	public static BigInt128 operator -(BigInt128 left, BigInt128 right)
	{
		return left.Subtract(right);
	}

	public static BigInt128 operator *(BigInt128 left, BigInt128 right)
	{
		return left.Multiply(right);
	}

	public static BigInt128 operator >>(BigInt128 left, int right)
	{
		return left.RShift(right);
	}

	public static BigInt128 operator <<(BigInt128 left, int right)
	{
		return left.LShift(right);
	}

	public readonly int CompareMagnitudes(BigInt128 right)
	{
		for (int i = 0; i < LENGTH; i++)
		{
			switch (_nums[i].CompareTo(right._nums[i]))
			{
				case > 0:
					return 1;
				case < 0:
					return -1;
			}
		}

		return 0;
	}

	public readonly int CompareTo(BigInt128 right)
	{
		bool isZero = true;
		for (int i = 0; i < LENGTH; i++)
		{
			switch (_nums[i].CompareTo(right._nums[i]))
			{
				case > 0:
					return _sign == 1 ? 1 : -1;
				case < 0:
					return right._sign == -1 ? 1 : -1;
			}

			if (_nums[i] != 0)
			{
				isZero = false;
			}
		}

		// At this point, all the numbers were the same. If zero, the signs can differ.
		// Otherwise, the signs can be compared.
		return isZero ? 0 : _sign.CompareTo(right._sign);
	}

	public override string ToString()
	{
		var builder = new StringBuilder();

		if (_sign < 0)
		{
			builder.Append('-');
		}

		builder.Append("0x");

		bool nonZero = false;

		for (int i = 0; i < LENGTH; i++)
		{
			if (nonZero || _nums[i] != 0 || i == LENGTH - 1)
			{
				builder.Append($"{_nums[i]:X4}");
				nonZero = true;
			}
		}

		return builder.ToString();
	}

	public readonly bool Equals(BigInt128 other)
	{
		return CompareTo(other) == 0;
	}

	public override readonly bool Equals(object? obj)
	{
		return obj is BigInt128 @int && Equals(@int);
	}

	public static bool operator ==(BigInt128 left, BigInt128 right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(BigInt128 left, BigInt128 right)
	{
		return !(left == right);
	}

	public override int GetHashCode()
	{
		throw new NotImplementedException();
		// throw HashCode.Combine(_sign.GetHashCode(), _nums.GetHashCode());
	}


	// From https://stackoverflow.com/a/1815371
	public static (uint product, uint carry) MulWithCarry(uint l, uint r)
	{
		uint hi(uint x)
		{
			return x >> 16;
		}

		uint lo(uint x)
		{
			return ((1U << 16) - 1) & x;
		}

		uint s0, s1, s2, s3;

		uint x = lo(l) * lo(r);
		s0 = lo(x);

		x = hi(l) * lo(r) + hi(x);
		s1 = lo(x);
		s2 = hi(x);

		x = s1 + lo(l) * hi(r);
		s1 = lo(x);

		x = s2 + hi(l) * hi(r) + hi(x);
		s2 = lo(x);
		s3 = hi(x);

		uint result = s1 << 16 | s0;
		uint carry = s3 << 16 | s2;

		return (result, carry);
	}

	private const int LENGTH = 4;

	public const int BITS_PER_NUM = 32;

	/// <summary>
	/// The internal numbers, stored from most-to-least significant.
	/// The ordering of the numbers was chosen for enhanced readability
	/// (i.e., so [0, 0, 0xDEAD, 0xBEEF] == 0xDEADBEEF).
	/// Stored as uint32 values to match the hsader, which is limited to 32 bits.
	/// </summary>
	private readonly ImmutableArray<uint> _nums;

	/// <summary>
	/// Sign of the number, either +/- 1.
	/// </summary>
	private readonly int _sign;
}
