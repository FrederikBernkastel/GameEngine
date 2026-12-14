namespace Engine.Tests;

/// <summary>Общие ассерты для тестов (сравнение векторов с точностью).</summary>
internal static class AssertExtensions
{
    public static void Vec3(Vector3 expected, Vector3 actual, int precision = 5)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Z, actual.Z, precision);
    }
}
