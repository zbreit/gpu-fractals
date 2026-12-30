namespace GpuFractals.Tests;

using System.Collections.Immutable;

[TestClass]
public sealed class BigInt128Tests
{
	private static readonly BigInt128 NegativeZero = new(-1, [0, 0, 0, 0]);

	/// <summary>
	/// Shorthand to create a <see cref="BigInt128" /> from <see cref="int"/>.
	/// </summary>
	private static BigInt128 B(int i)
	{
		return new BigInt128(i);
	}

	/// <summary>
	/// Shorthand to create a <see cref="BigInt128" /> from <see cref="uint"/>.
	/// </summary>
	private static BigInt128 B(uint i)
	{
		return new BigInt128(i);
	}

	/// <summary>
	/// Shorthand to create a <see cref="BigInt128" /> from a sign and a list.
	/// </summary>
	private static BigInt128 B(int sign, ImmutableArray<uint> nums)
	{
		return new BigInt128(sign, nums);
	}

	[TestMethod]
	public void TestSmallNumComparisons()
	{
		// Positives
		Assert.IsGreaterThan(B(0), B(1));
		Assert.IsLessThan(B(1), B(0));
		Assert.AreEqual(B(1), B(1));

		// Negatives
		Assert.IsGreaterThan(B(-2), B(-1));
		Assert.IsLessThan(B(-1), B(-2));
		Assert.AreEqual(B(-1), B(-1));

		// Mixed signs
		Assert.IsGreaterThan(B(-1), B(1));
		Assert.IsGreaterThan(B(-2), B(1));
		Assert.IsLessThan(B(1), B(-1));
		Assert.IsLessThan(B(1), B(-2));

		// Zero
		Assert.AreEqual(B(0), B(0));
		Assert.AreEqual(NegativeZero, B(0));
	}

	[TestMethod]
	public void TestLargeComparisons()
	{
		// Positives
		Assert.IsGreaterThan(B(1, [0, 0, 0, 1]), B(1, [0, 0, 1, 0]));
		Assert.IsGreaterThan(B(1, [0, 0, 0, 2]), B(1, [0, 0, 1, 0]));
		Assert.AreEqual(B(1, [1, 2, 3, 4]), B(1, [1, 2, 3, 4]));

		// Negatives
		Assert.IsLessThan(B(-1, [0, 0, 0, 1]), B(-1, [0, 0, 1, 0]));
		Assert.IsLessThan(B(-1, [0, 0, 0, 2]), B(-1, [0, 0, 1, 0]));
		Assert.AreEqual(B(-1, [1, 2, 3, 4]), B(-1, [1, 2, 3, 4]));

		// Mixed signs
		Assert.IsGreaterThan(B(-1, [0, 0, 0, 1]), B(1, [0, 0, 0, 1]));
		Assert.IsGreaterThan(B(-1, [0, 0, 0, 2]), B(1, [0, 0, 0, 1]));
		Assert.IsLessThan(B(1, [0, 0, 0, 1]), B(-1, [0, 0, 0, 1]));
		Assert.IsLessThan(B(1, [0, 0, 0, 1]), B(-1, [0, 0, 0, 2]));
	}

	[TestMethod]
	public void TestNegation()
	{
		Assert.AreEqual(B(-1), -B(1));
		Assert.AreEqual(B(1), -B(-1));
	}

	[TestMethod]
	public void TestAddition()
	{
		Assert.AreEqual(B(5), B(3) + B(2));
		Assert.AreEqual(B(1), B(3) + B(-2));
		Assert.AreEqual(B(-1), B(-3) + B(2));
		Assert.AreEqual(B(-5), B(-3) + B(-2));
		Assert.AreEqual(B(1, [0, 0, 1, 0]), B(1, [0, 0, 0, uint.MaxValue]) + B(1));
		Assert.AreEqual(B(0), BigInt128.MaxValue + B(1));
	}

	[TestMethod]
	public void TestSubtraction()
	{
		Assert.AreEqual(B(1), B(3) - B(2));
		Assert.AreEqual(B(5), B(3) - B(-2));
		Assert.AreEqual(B(-5), B(-3) - B(2));
		Assert.AreEqual(B(-1), B(-3) - B(-2));
		Assert.AreEqual(B(1, [0, uint.MaxValue, uint.MaxValue, uint.MaxValue]), B(1, [1, 0, 0, 0]) - B(1));
		Assert.AreEqual(B(0), BigInt128.MinValue - B(1));
	}

	[TestMethod]
	public void TestMulWithCarry()
	{
		Assert.AreEqual((100u, 0u), BigInt128.MulIntsWithCarry(20, 5));
		Assert.AreEqual((0u, 1u), BigInt128.MulIntsWithCarry(1u << 31, 2));

		ulong result = ((ulong)uint.MaxValue) * uint.MaxValue;
		uint hi = (uint)(result >> 32);
		uint lo = (uint)(result & uint.MaxValue);
		Assert.AreEqual((lo, hi), BigInt128.MulIntsWithCarry(uint.MaxValue, uint.MaxValue));
	}

	[TestMethod]
	public void TestMultiply()
	{
		// Confirm signs are correct
		Assert.AreEqual(B(6), B(2) * B(3));
		Assert.AreEqual(B(-6), B(-2) * B(3));
		Assert.AreEqual(B(-6), B(2) * B(-3));
		Assert.AreEqual(B(6), B(-2) * B(-3));

		// Confirm basic overflow example
		ulong result = ((ulong)uint.MaxValue) * uint.MaxValue;
		uint hi = (uint)(result >> 32);
		uint lo = (uint)(result & uint.MaxValue);
		Assert.AreEqual(B(1, [0, 0, hi, lo]), B(uint.MaxValue) * B(uint.MaxValue));

		// Confirm max overflow example
		Assert.AreEqual(B(1), BigInt128.MaxValue * BigInt128.MaxValue);
	}

	[TestMethod]
	public void TestRightShift()
	{
		Assert.AreEqual(B(0), B(1, [0x1, 0, 0, 0]) >> 3000);
		Assert.AreEqual(B(1, [0, 0, 0, 0x1]), B(1, [0, 0, 0, 0x10]) >> 4);
		Assert.AreEqual(B(1, [0, 1, 2, 3]), B(1, [1, 2, 3, 4]) >> 32);
		Assert.AreEqual(B(1, [0, 1, 2, 3]), B(1, [2, 4, 6, 8]) >> 33);
		Assert.AreEqual(B(1, [0, 0, 1, 2]), B(1, [1, 2, 3, 4]) >> 64);
		Assert.AreEqual(B(1, [0x00123456, 0x789ABCDE, 0xF0123456, 0x789ABCDE]), B(1, [0x01234567, 0x89ABCDEF, 0x01234567, 0x89ABCDEF]) >> 4);
		Assert.AreEqual(B(1, [0, 0x00123456, 0x789ABCDE, 0xF0123456]), B(1, [0x01234567, 0x89ABCDEF, 0x01234567, 0x89ABCDEF]) >> 36);

		Assert.AreEqual(B(1), B(1, [0x80000000, 0, 0, 0]) >> 127);

		Assert.AreEqual(B(-1), B(-2) >> 1);
	}


	[TestMethod]
	public void TestLeftShift()
	{
		Assert.AreEqual(B(0), B(1) << 3000);
		Assert.AreEqual(B(2), B(1) << 1);
		Assert.AreEqual(B(1, [2, 3, 4, 0]), B(1, [1, 2, 3, 4]) << 32);
		Assert.AreEqual(B(1, [3, 4, 0, 0]), B(1, [1, 2, 3, 4]) << 64);
		Assert.AreEqual(B(1, [4, 6, 8, 0]), B(1, [1, 2, 3, 4]) << 33);
		Assert.AreEqual(B(1, [0x12345678, 0x9ABCDEF0, 0x12345678, 0x9ABCDEF0]), B(1, [0x01234567, 0x89ABCDEF, 0x01234567, 0x89ABCDEF]) << 4);
		Assert.AreEqual(B(1, [0x9ABCDEF0, 0x12345678, 0x9ABCDEF0, 0]), B(1, [0x01234567, 0x89ABCDEF, 0x01234567, 0x89ABCDEF]) << 36);

		Assert.AreEqual(B(1, [0x80000000, 0, 0, 0]), B(1) << 127);
		Assert.AreEqual(B(-2), B(-1) << 1);
	}

	[TestMethod]
	public void TestOr()
	{
		Assert.AreEqual(BigInt128.MaxValue, B(0) | BigInt128.MaxValue);
		Assert.AreEqual(BigInt128.MaxValue, BigInt128.MaxValue | B(0));
		Assert.AreEqual(BigInt128.MaxValue, BigInt128.MaxValue | BigInt128.MaxValue);
		Assert.AreEqual(B(0), B(0) | B(0));
		Assert.AreEqual(B(1, [1, 1, 3, 1]), B(1, [1, 0, 2, 0]) | B(1, [0, 1, 1, 1]));
	}

	[TestMethod]
	public void TestDivide()
	{
		Assert.AreEqual(B(3), B(6) / B(2));
		Assert.AreEqual(B(3), B(7) / B(2));
		Assert.AreEqual(B(-3), B(-7) / B(2));
		Assert.AreEqual(B(-3), B(7) / B(-2));
		Assert.AreEqual(B(3), B(-7) / B(-2));

		// Large values
		Assert.AreEqual(B(1, [0, 0, uint.MaxValue / 2 + 1, 0]), B(1, [0, 1, 0, 0]) / B(2));
		Assert.AreEqual(B(1), BigInt128.MaxValue / BigInt128.MaxValue);
		Assert.AreEqual(B(0), B(1) / BigInt128.MaxValue);

		// Divide by 0
		Assert.ThrowsExactly<DivideByZeroException>(() => B(1) / B(0));
	}
}
