using GpuFractals.Core;

namespace GpuFractals.Tests;

using fp64 = FixedPoint8_56;
using i64 = BigInt64;

[TestClass]
public class FixedPointTests
{
    [TestMethod]
    public void TestIntConstruction()
    {
        Assert.AreEqual(new i64(1, [0xFF000000, 0]), new fp64(0xFF).Num);
        Assert.AreEqual(new i64(-1, [0xFF000000, 0]), new fp64(-0xFF).Num);
    }

    [TestMethod]
    public void TestFloatConstruction()
    {
        Assert.AreEqual(new i64(1, [0x00800000, 0]), new fp64(0.5f).Num);
        Assert.AreEqual(new i64(1, [0x00400000, 0]), new fp64(0.25d).Num);
        Assert.AreEqual(new i64(-1, [0x00800000, 0]), new fp64(-0.5f).Num);
        Assert.AreEqual(new i64(-1, [0x00400000, 0]), new fp64(-0.25d).Num);
    }

    [TestMethod]
    public void TestComparisons()
    {
        // Both
        Assert.IsLessThan(new fp64(10.20), new fp64(10.19));
        Assert.IsGreaterThan(new fp64(10.19), new fp64(10.20));
        Assert.AreEqual(new fp64(10.20), new fp64(10.20));

        // Int Part
        Assert.IsGreaterThan(new fp64(1), new fp64(2));
        Assert.IsLessThan(new fp64(2), new fp64(1));
        Assert.AreEqual(new fp64(255), new fp64(255));

        // Decimal Part
        Assert.IsGreaterThan(new fp64(0.25), new fp64(0.5));
        Assert.IsLessThan(new fp64(0.5), new fp64(0.25));
        Assert.AreEqual(new fp64(0.25), new fp64(0.25));
    }

    [TestMethod]
    public void TestAddition()
    {
        Assert.AreEqual(new fp64(10), new fp64(5.25) + new fp64(4.75));
        Assert.AreEqual(new fp64(14.5), new fp64(20) + new fp64(-5.5));
        Assert.AreEqual(new fp64(14.5), new fp64(-5.5) + new fp64(20));
        Assert.AreEqual(new fp64(-11), new fp64(-5.5) + new fp64(-5.5));

        // Overflow
        Assert.AreEqual(new fp64(0.5), new fp64(255.5) + new fp64(1));
    }


    [TestMethod]
    public void TestSubtraction()
    {
        Assert.AreEqual(new fp64(0.5), new fp64(5.25) - new fp64(4.75));
        Assert.AreEqual(new fp64(25.5), new fp64(20) - new fp64(-5.5));
        Assert.AreEqual(new fp64(-25.5), new fp64(-5.5) - new fp64(20));
        Assert.AreEqual(new fp64(0.25), new fp64(-5.5) - new fp64(-5.75));

        // Overflow
        Assert.AreEqual(new fp64(0.5), new fp64(255.5) - new fp64(-1));
    }

    [TestMethod]
    public void TestMultiplication()
    {
        Assert.AreEqual(new fp64(8), new fp64(4) * new fp64(2));
        Assert.AreEqual(new fp64(21), new fp64(3) * new fp64(7));
        Assert.AreEqual(new fp64(0.125), new fp64(0.5) * new fp64(0.25));
        Assert.AreEqual(new fp64(-0.125), new fp64(-0.5) * new fp64(0.25));
        Assert.AreEqual(new fp64(-0.125), new fp64(0.5) * new fp64(-0.25));
        Assert.AreEqual(new fp64(0.125), new fp64(-0.5) * new fp64(-0.25));

        // Test integer overflow examples (max = 255)
        Assert.AreEqual(new fp64(0), new fp64(128) * new fp64(2));
        Assert.AreEqual(new fp64(64), new fp64(2.5) * new fp64(128));
    }

    [TestMethod]
    public void TestDivide()
    {
        static void AssertApproxEquals(fp64 expected, fp64 val, double epsilon = 1e-10)
        {
            Assert.IsLessThan(new fp64(epsilon), (expected - val).Abs());
        }

        AssertApproxEquals(new fp64(4), new fp64(8) / new fp64(2));
        AssertApproxEquals(new fp64(1.0 / 8), new fp64(1) / new fp64(8));
        AssertApproxEquals(new fp64(2.0 / 128), new fp64(2) / new fp64(128));
        AssertApproxEquals(new fp64(7.0 / 4), new fp64(7) / new fp64(4));
        AssertApproxEquals(new fp64(0.5 / 0.125), new fp64(0.5) / new fp64(0.125));
        AssertApproxEquals(new fp64(-0.5 / -0.125), new fp64(-0.5) / new fp64(-0.125));
        AssertApproxEquals(new fp64(0.5 / -0.125), new fp64(0.5) / new fp64(-0.125));
        AssertApproxEquals(new fp64(-0.5 / -0.125), new fp64(-0.5) / new fp64(-0.125));

        AssertApproxEquals(new fp64(1), new fp64(255) / new fp64(255));
        AssertApproxEquals(new fp64(255.0 / 2), new fp64(255) / new fp64(2));

        AssertApproxEquals(new fp64(-2 / 0.11), new fp64(-2) / new fp64(0.11));
        AssertApproxEquals(new fp64(-2 / 0.91), new fp64(-2) / new fp64(0.91));
    }

    [TestMethod]
    public void TestToFloat()
    {
        Assert.AreEqual(2.5f, new fp64(2.5f).ToFloat(), delta: 1e-5f);
        Assert.AreEqual(255.1234, new fp64(255.1234).ToFloat(), delta: 1e-5f);
        Assert.AreEqual(1e-10, new fp64(1e-10).ToFloat(), delta: 1e-12f);
        Assert.AreEqual(-1e-10, new fp64(-1e-10).ToFloat(), delta: 1e-12f);
    }
}
