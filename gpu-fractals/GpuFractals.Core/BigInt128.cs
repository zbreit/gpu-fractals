using System;
using System.Diagnostics;
using System.Text;

namespace GpuFractals;

/// <summary>
/// A big integer class with a fixed number of bytes
/// </summary>
public struct BigInt128 : IComparable<BigInt128>, IEquatable<BigInt128>
{
	public BigInt128(uint num)
	{
		_nums[0] = num;
		_sign = 1;
	}

	public BigInt128(int num)
	{
		if (num >= 0)
		{
			_nums[0] = (uint)num;
			_sign = 1;
		}
		else
		{
			_nums[0] = (uint)(-num);
			_sign = -1;
		}
	}

	public BigInt128(int sign, uint[] nums)
	{
		Debug.Assert(Math.Abs(sign) == 1);
		Debug.Assert(nums.Length == LENGTH);

		_sign = sign;
		Array.Copy(nums, _nums, LENGTH);
	}

	public BigInt128(BigInt128 other)
	{
		Copy(other);
	}

	public void Copy(BigInt128 other)
	{
		this = other;

		// Deep copy the numbers
		Array.Copy(other._nums, _nums, LENGTH);
	}

	public void Negate()
	{
		_sign = -_sign;
	}

	public void Add(BigInt128 right)
	{
		if (_sign != right._sign)
		{
			right.Negate();
			Subtract(right);
			return;
		}

		uint carry = 0;
		for (int i = 0; i < LENGTH; i++)
		{
			var sum = _nums[i] + right._nums[i] + carry;
			carry = (sum < _nums[i] || sum < right._nums[i]) ? 1u : 0;
			_nums[i] = sum;
		}
	}

	public void Subtract(BigInt128 right)
	{
		if (_sign != right._sign)
		{
			right.Negate();
			Add(right);
			return;
		}

		// Subtracting away a larger number, so we have to flip signs
		if (CompareTo(right) < 0)
		{
			right.Subtract(this);
			Copy(right);
			_sign = -_sign;
			return;
		}

		// At this point, we know that the signs match and
		// magnitude(this) >= magnitude(right). We can safely subtract.
		uint borrow = 0;
		for (int i = 0; i < LENGTH; i++)
		{
			var result = _nums[i] - borrow - right._nums[i];

			// We have a borrow if our result is larger than we were or
			// If we had nothing to borrow against.
			borrow = (result > _nums[i] || _nums[i] < borrow) ? 1u : 0;
			_nums[i] = result;
		}

		Debug.Assert(borrow == 0);
	}

	// public static BigInt128 operator +(BigInt128 left, BigInt128 right)
	// {
	// 	left.Add(right);
	// 	return left;
	// }

	// public static BigInt128 operator -(BigInt128 num)
	// {
	// 	num.Negate();
	// 	return num;
	// }

	// public static BigInt128 operator -(BigInt128 left, BigInt128 right)
	// {
	// 	left.Subtract(right);
	// 	return left;
	// }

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

		bool hasNum = false;

		for (Int32 i = LENGTH - 1; i >= 0; i--)
		{
			if (hasNum || _nums[i] != 0)
			{
				builder.Append($"{_nums[i]:X4}");
				hasNum = true;
			}
		}

		return builder.ToString();
	}

	public readonly bool Equals(BigInt128 other)
	{
		return CompareTo(other) == 0;
	}

	private const int LENGTH = 4;

	/// <summary>
	/// The internal numbers, stored from least-to-most significant.
	/// Stored as uint32 values so we can do overflow detection.
	/// </summary>
	private uint[] _nums = new uint[LENGTH];

	/// <summary>
	/// Sign of the number, either +/- 1.
	/// </summary>
	private int _sign;
}
