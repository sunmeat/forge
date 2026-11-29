using System.Numerics;

namespace Sunmeat.Forge;

public static partial class ForgeFixtures
{
    /// <summary>Returns deterministic boundary values for supported scalar and nullable scalar types.</summary>
    public static IReadOnlyList<T> EdgeCases<T>()
    {
        var requested = typeof(T);
        var type = Nullable.GetUnderlyingType(requested) ?? requested;
        object?[] values;
        if (type == typeof(string)) values = Text().Cast<object?>().Concat(new object?[] { "\u0000", "\u200b", "a\r\nb", new string('x', 256) }).ToArray();
        else if (type == typeof(bool)) values = [false, true];
        else if (type == typeof(byte)) values = new byte[] { 0, 1, byte.MaxValue }.Cast<object?>().ToArray();
        else if (type == typeof(sbyte)) values = new sbyte[] { sbyte.MinValue, -1, 0, 1, sbyte.MaxValue }.Cast<object?>().ToArray();
        else if (type == typeof(short)) values = new short[] { short.MinValue, -1, 0, 1, short.MaxValue }.Cast<object?>().ToArray();
        else if (type == typeof(ushort)) values = new ushort[] { 0, 1, ushort.MaxValue }.Cast<object?>().ToArray();
        else if (type == typeof(int)) values = Integers().Cast<object?>().ToArray();
        else if (type == typeof(uint)) values = [0u, 1u, uint.MaxValue];
        else if (type == typeof(long)) values = [long.MinValue, -1L, 0L, 1L, long.MaxValue];
        else if (type == typeof(ulong)) values = [0UL, 1UL, ulong.MaxValue];
        else if (type == typeof(Int128)) values = [Int128.MinValue, (Int128)(-1), Int128.Zero, Int128.One, Int128.MaxValue];
        else if (type == typeof(UInt128)) values = [UInt128.Zero, UInt128.One, UInt128.MaxValue];
        else if (type == typeof(decimal)) values = [decimal.MinValue, -1m, -0.0000000000000000000000000001m, 0m, 0.0000000000000000000000000001m, 1m, decimal.MaxValue];
        else if (type == typeof(double)) values = [double.NegativeInfinity, double.MinValue, -1d, -double.Epsilon, -0d, 0d, double.Epsilon, 1d, double.MaxValue, double.PositiveInfinity, double.NaN];
        else if (type == typeof(float)) values = [float.NegativeInfinity, float.MinValue, -1f, -float.Epsilon, -0f, 0f, float.Epsilon, 1f, float.MaxValue, float.PositiveInfinity, float.NaN];
        else if (type == typeof(Half)) values = [Half.NegativeInfinity, Half.MinValue, (Half)(-1), -Half.Epsilon, (Half)0, Half.Epsilon, (Half)1, Half.MaxValue, Half.PositiveInfinity, Half.NaN];
        else if (type == typeof(char)) values = ['\0', '\t', ' ', 'A', 'Ї', '東', char.MaxValue];
        else if (type == typeof(Guid)) values = [Guid.Empty, new Guid("ffffffff-ffff-ffff-ffff-ffffffffffff")];
        else if (type == typeof(DateOnly)) values = [DateOnly.MinValue, new DateOnly(2000, 2, 29), new DateOnly(2024, 12, 31), DateOnly.MaxValue];
        else if (type == typeof(DateTime)) values = [DateTime.MinValue, DateTime.UnixEpoch, new DateTime(2000, 2, 29, 0, 0, 0, DateTimeKind.Utc), DateTime.MaxValue];
        else if (type == typeof(DateTimeOffset)) values = [DateTimeOffset.MinValue, DateTimeOffset.UnixEpoch, DateTimeOffset.MaxValue];
        else if (type == typeof(TimeOnly)) values = [TimeOnly.MinValue, new TimeOnly(12, 0), TimeOnly.MaxValue];
        else if (type == typeof(TimeSpan)) values = [TimeSpan.MinValue, TimeSpan.FromTicks(-1), TimeSpan.Zero, TimeSpan.FromTicks(1), TimeSpan.MaxValue];
        else if (type.IsEnum) values = Enum.GetValues(type).Cast<object?>().Distinct().ToArray();
        else throw new NotSupportedException("Use a typed projection for custom model boundary cases.");
        if (Nullable.GetUnderlyingType(requested) is not null) values = [null, .. values];
        return Array.AsReadOnly(values.Select(value => (T)value!).ToArray());
    }

    /// <summary>Projects scalar boundaries into custom models using a caller-supplied factory.</summary>
    public static IReadOnlyList<TModel> EdgeCases<TModel, TValue>(Func<TValue, TModel> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        return Array.AsReadOnly(EdgeCases<TValue>().Select(factory).ToArray());
    }

    /// <summary>Returns the closest representable integers inside and outside the inclusive bounds.</summary>
    public static IReadOnlyList<T> Around<T>(T minimum, T maximum) where T : IBinaryInteger<T>, IMinMaxValue<T>
    {
        if (minimum > maximum) throw new ArgumentOutOfRangeException(nameof(maximum));
        var values = new List<T>(6);
        if (minimum > T.MinValue) values.Add(minimum - T.One);
        values.Add(minimum);
        if (minimum < maximum) values.Add(minimum + T.One);
        if (maximum > minimum) values.Add(maximum - T.One);
        values.Add(maximum);
        if (maximum < T.MaxValue) values.Add(maximum + T.One);
        return Array.AsReadOnly(values.Distinct().Order().ToArray());
    }

    /// <summary>Returns the closest representable integers outside the inclusive bounds.</summary>
    public static IReadOnlyList<T> InvalidIntegers<T>(T minimum, T maximum) where T : IBinaryInteger<T>, IMinMaxValue<T> =>
        Array.AsReadOnly(Around(minimum, maximum).Where(value => value < minimum || value > maximum).ToArray());
}
