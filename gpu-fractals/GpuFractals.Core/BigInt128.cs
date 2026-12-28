using System;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;

namespace GpuFractals;

/// <summary>
/// A big integer class with a fixed number of bytes
/// </summary>
public readonly struct BigInt128 : IComparable<BigInt128>, IEquatable<BigInt128>
{
	public static readonly BigInt128 MaxValue = new(1, [uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue]);
	public static readonly BigInt128 MinValue = -MaxValue;

	public BigInt128(uint num)
	{
		_nums = [num, 0u, 0u, 0u];
		_sign = 1;
	}

	public BigInt128(int num)
	{
		if (num >= 0)
		{
			_nums = [(uint)num, 0, 0, 0];
			_sign = 1;
		}
		else
		{
			_nums = [(uint)-num, 0, 0, 0];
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
		for (int i = 0; i < LENGTH; i++)
		{
			var sum = _nums[i] + right._nums[i] + carry;
			carry = (sum < _nums[i] || sum < right._nums[i]) ? 1u : 0;
			builder.Add(sum);
		}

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
		for (int i = 0; i < LENGTH; i++)
		{
			var result = _nums[i] - borrow - right._nums[i];

			// We have to borrow from the next digit if our result is ever larger than
			// the current minuend.
			borrow = (result > _nums[i]) ? 1u : 0;
			builder.Add(result);
		}

		Debug.Assert(borrow == 0);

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


	public readonly int CompareMagnitudes(BigInt128 right)
	{
		for (int i = LENGTH - 1; i >= 0; i--)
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
		for (int i = LENGTH - 1; i >= 0; i--)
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

		for (int i = LENGTH - 1; i >= 0; i--)
		{
			if (nonZero || _nums[i] != 0 || i == 0)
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

	private const int LENGTH = 4;

	/// <summary>
	/// The internal numbers, stored from least-to-most significant.
	/// Stored as uint32 values so we can do overflow detection.
	/// </summary>
	private readonly ImmutableArray<uint> _nums;

	/// <summary>
	/// Sign of the number, either +/- 1.
	/// </summary>
	private readonly int _sign;
}
