using System.Collections.Immutable;
using System.Diagnostics;

namespace GpuFractals;

/// <summary>
/// A big integer class with a fixed number of bytes.
/// NOTE: There already exists a <see cref="Int128" /> class.
/// This manual implementation is useful for testing the equivalent shader code, however.
/// </summary>
public readonly struct BigInt128 : IComparable<BigInt128>, IEquatable<BigInt128>, IComparable<int>
{
	public static readonly BigInt128 MaxValue = new(1, [uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue]);
	public static readonly BigInt128 MinValue = -MaxValue;

	public BigInt128(uint num)
	{
		Nums = [0u, 0u, 0u, num];
		Sign = 1;
	}

	public BigInt128(int num)
	{
		if (num >= 0)
		{
			Nums = [0, 0, 0, (uint)num];
			Sign = 1;
		}
		else
		{
			Nums = [0, 0, 0, (uint)-num];
			Sign = -1;
		}
	}

	public BigInt128(int sign, ImmutableArray<uint> nums)
	{
		Debug.Assert(Math.Abs(sign) == 1);
		Debug.Assert(nums.Length == LENGTH);

		Sign = sign;
		Nums = nums;
	}

	public BigInt128(BigInt128 other)
	{
		this = other;
	}

	public BigInt128(int sign, UInt128 mag)
	{
		var builder = ImmutableArray.CreateBuilder<uint>(LENGTH);

		for (int i = 0; i < LENGTH; i++)
		{
			builder.Add((uint)(mag >> (BITS_PER_NUM * (LENGTH - i - 1))));
		}

		Sign = sign;
		Nums = builder.MoveToImmutable();
	}

	public readonly BigInt128 Negate()
	{
		return new BigInt128(-Sign, Nums);
	}

	private readonly BigInt128 _AddSameSign(BigInt128 right)
	{
		var builder = ImmutableArray.CreateBuilder<uint>(LENGTH);

		uint carry = 0;
		for (int i = LENGTH - 1; i >= 0; i--)
		{
			var sum = Nums[i] + right.Nums[i] + carry;
			carry = (sum < Nums[i] || sum < right.Nums[i]) ? 1u : 0;
			builder.Add(sum);
		}

		builder.Reverse();

		return new BigInt128(Sign, builder.MoveToImmutable());
	}


	/// <summary>
	/// Subtracts two numbers where abs(left) >= abs(right) and
	/// sign(left) == sign(right).
	/// </summary>
	/// <param name="right"></param>
	/// <returns></returns>
	private readonly BigInt128 _SubtractSameSignUnsafe(BigInt128 right)
	{
		var builder = ImmutableArray.CreateBuilder<uint>(LENGTH);

		uint borrow = 0;
		for (int i = LENGTH - 1; i >= 0; i--)
		{
			var result = Nums[i] - borrow - right.Nums[i];

			// We have to borrow from the next digit if our result is ever larger than
			// the current minuend.
			borrow = (result > Nums[i]) ? 1u : 0;
			builder.Add(result);
		}

		Debug.Assert(borrow == 0);

		builder.Reverse();

		return new BigInt128(Sign, builder.MoveToImmutable());
	}


	private readonly BigInt128 _SubtractSameSign(BigInt128 right)
	{
		// Subtracting away a larger magnitude number, so we have to flip the
		// direction of subtraction.
		if (CompareMagnitudes(right) < 0)
		{
			return right._SubtractSameSignUnsafe(this).Negate();
		}

		return _SubtractSameSignUnsafe(right);
	}



	public readonly BigInt128 Add(BigInt128 right)
	{
		return Sign.CompareTo(right.Sign) switch
		{
			> 0 => _SubtractSameSign(right.Negate()),
			< 0 => right._SubtractSameSign(Negate()),
			_ => _AddSameSign(right),
		};
	}

	public BigInt128 Subtract(BigInt128 right)
	{
		return Sign.CompareTo(right.Sign) switch
		{
			> 0 or < 0 => _AddSameSign(right.Negate()),
			_ => _SubtractSameSign(right),
		};
	}

	public BigInt128 Multiply(BigInt128 right)
	{
		var builder = ImmutableArray.CreateBuilder<uint>(LENGTH);
		for (int i = 0; i < LENGTH; i++)
		{
			builder.Add(0);
		}

		for (int rDigit = LENGTH - 1; rDigit >= 0; rDigit--)
		{
			uint carry = 0;
			for (int lDigit = LENGTH - 1; lDigit + rDigit - LENGTH + 1 >= 0; lDigit--)
			{
				var (prod, new_carry) = MulIntsWithCarry(Nums[lDigit], right.Nums[rDigit]);

				var destDigit = rDigit + lDigit - LENGTH + 1;
				var old = builder[destDigit];
				builder[destDigit] += prod + carry;

				// Handle any overflow while performing the addition of the partial products.
				while (destDigit > 0 && old > builder[destDigit])
				{
					destDigit--;
					old = builder[destDigit];
					builder[destDigit] += 1;
				}

				carry = new_carry;
			}
		}

		return new BigInt128(Sign * right.Sign, builder.MoveToImmutable());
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
				uint lo = Nums[src] >> partialShifts;
				builder.Add(carry | lo);

				carry = (Nums[src] << carryShifts) & carryMask;
			}
		}

		return new BigInt128(Sign, builder.MoveToImmutable());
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
				uint hi = Nums[src] << partialShifts;
				builder.Add(hi | carry);

				carry = (Nums[src] >> carryShifts) & carryMask;
			}
		}

		builder.Reverse();

		return new BigInt128(Sign, builder.MoveToImmutable());
	}

	public BigInt128 BitwiseOr(BigInt128 right)
	{
		var builder = ImmutableArray.CreateBuilder<uint>(LENGTH);

		for (int i = 0; i < LENGTH; i++)
		{
			builder.Add(Nums[i] | right.Nums[i]);
		}

		return new BigInt128(Sign, builder.MoveToImmutable());
	}

	public BigInt128 Divide(BigInt128 right)
	{
		return DivRem(right).quotient;
	}

	public (BigInt128 quotient, BigInt128 remainder) DivRem(BigInt128 right)
	{
		// Screw it, we don't need to replicate division in the shader,
		// so we can rely on C#.
		UInt128 l = GetMagnitude();
		UInt128 r = right.GetMagnitude();

		var result = UInt128.DivRem(l, r);

		return (
			new BigInt128(Sign * right.Sign, result.Quotient),
			new BigInt128(1, result.Remainder)
		);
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

	public static BigInt128 operator |(BigInt128 left, BigInt128 right)
	{
		return left.BitwiseOr(right);
	}

	public static BigInt128 operator /(BigInt128 left, BigInt128 right)
	{
		return left.Divide(right);
	}

	public readonly int CompareMagnitudes(BigInt128 right)
	{
		for (int i = 0; i < LENGTH; i++)
		{
			switch (Nums[i].CompareTo(right.Nums[i]))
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
			switch (Nums[i].CompareTo(right.Nums[i]))
			{
				case > 0:
					return Sign == 1 ? 1 : -1;
				case < 0:
					return right.Sign == -1 ? 1 : -1;
			}

			if (Nums[i] != 0)
			{
				isZero = false;
			}
		}

		// At this point, all the numbers were the same. If zero, the signs can differ.
		// Otherwise, the signs can be compared.
		return isZero ? 0 : Sign.CompareTo(right.Sign);
	}

	public UInt128 GetMagnitude()
	{
		UInt128 num = 0;

		for (int i = 0; i < LENGTH; i++)
		{
			num |= (UInt128)Nums[i] << (BITS_PER_NUM * (LENGTH - i - 1));
		}

		return num;
	}

	public override string ToString()
	{
		UInt128 magnitude = GetMagnitude();
		if (Sign == -1)
		{
			return $"-{magnitude:X}";
		}

		return $"{magnitude:X}";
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
		return HashCode.Combine(Sign, Nums);
	}

	public static (BigInt128 product, BigInt128 carry) MulWithCarry(BigInt128 l, BigInt128 r)
	{
		const int HALF_WORD_BITS = 64;
		BigInt128 loMask = (new BigInt128(1) << HALF_WORD_BITS) - new BigInt128(1);
		BigInt128 hi(BigInt128 x)
		{
			return x >> HALF_WORD_BITS;
		}

		BigInt128 lo(BigInt128 x)
		{
			return x << HALF_WORD_BITS >> HALF_WORD_BITS;
			// return x & loMask;
		}

		BigInt128 s0, s1, s2, s3;

		BigInt128 x = lo(l) * lo(r);
		s0 = lo(x);

		x = hi(l) * lo(r) + hi(x);
		s1 = lo(x);
		s2 = hi(x);

		x = s1 + lo(l) * hi(r);
		s1 = lo(x);

		x = s2 + hi(l) * hi(r) + hi(x);
		s2 = lo(x);
		s3 = hi(x);

		BigInt128 result = s1 << HALF_WORD_BITS | s0;
		BigInt128 carry = s3 << HALF_WORD_BITS | s2;

		return (result, carry);
	}

	// From https://stackoverflow.com/a/1815371
	public static (uint product, uint carry) MulIntsWithCarry(uint l, uint r)
	{
		const int HALF_WORD_BITS = 16;
		uint hi(uint x)
		{
			return x >> HALF_WORD_BITS;
		}

		uint lo(uint x)
		{
			return ((1U << HALF_WORD_BITS) - 1) & x;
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

		uint result = s1 << HALF_WORD_BITS | s0;
		uint carry = s3 << HALF_WORD_BITS | s2;

		return (result, carry);
	}

	public int CompareTo(int other)
	{
		return CompareTo(new BigInt128(other));
	}

	private const int LENGTH = 4;

	public const int BITS_PER_NUM = 32;

	/// <summary>
	/// The internal numbers, stored from most-to-least significant.
	/// The ordering of the numbers was chosen for enhanced readability
	/// (i.e., so [0, 0, 0xDEAD, 0xBEEF] == 0xDEADBEEF).
	/// Stored as uint32 values to match the shader, which is limited to 32 bits.
	/// </summary>
	public readonly ImmutableArray<uint> Nums;

	/// <summary>
	/// Sign of the number, either +/- 1.
	/// </summary>
	public readonly int Sign;
}
