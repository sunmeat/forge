namespace Sunmeat.Forge.Tests;

public sealed class NegativeFixtureTests
{
    [Fact]
    public void TypedBoundariesCoverNumericUnicodeNullableAndDateValues()
    {
        Assert.Contains(int.MinValue, Forge.EdgeCases<int>());
        Assert.Contains(ulong.MaxValue, Forge.EdgeCases<ulong>());
        Assert.Contains(decimal.MaxValue, Forge.EdgeCases<decimal>());
        Assert.Contains(double.NaN, Forge.EdgeCases<double>());
        Assert.Contains(double.PositiveInfinity, Forge.EdgeCases<double>());
        Assert.Contains("\u0000", Forge.EdgeCases<string>());
        Assert.Contains(DateOnly.MaxValue, Forge.EdgeCases<DateOnly>());
        Assert.Contains(null, Forge.EdgeCases<int?>());
        Assert.Contains(DayOfWeek.Monday, Forge.EdgeCases<DayOfWeek>());
        Assert.Equal([17, 18, 19, 64, 65, 66], ForgeFixtures.Around(18, 65));
        Assert.Equal([17, 66], ForgeFixtures.InvalidIntegers(18, 65));
        Assert.Empty(ForgeFixtures.InvalidIntegers(int.MinValue, int.MaxValue));
        Assert.Equal([0, 1], ForgeFixtures.Around(0u, 0u).Select(x => (int)x));
        Assert.Throws<NotSupportedException>(() => Forge.EdgeCases<User>());
        Assert.Contains(ForgeFixtures.EdgeCases<User, int>(age => new User(age, "fixture@example.test")), user => user.Age == int.MaxValue);
    }

    [Fact]
    public void MixedCasesHaveExactCountAndVerifiedMetadata()
    {
        var cases = Builder(42).Generate(100, .25);
        Assert.Equal(100, cases.Count);
        Assert.Equal(25, cases.Count(item => item.IsInvalid));
        Assert.All(cases, item =>
        {
            Assert.Equal(item.Value.Age < 18 || item.Value.Age > 65, item.Violations.Any(v => v.Code == "AGE_RANGE"));
            Assert.Equal(!System.Net.Mail.MailAddress.TryCreate(item.Value.Email, out _), item.Violations.Any(v => v.Code == "EMAIL_FORMAT"));
        });
        Assert.Contains(cases, item => item.Violations.Any(v => v.Code == "AGE_RANGE"));
        Assert.Contains(cases, item => item.Violations.Any(v => v.Code == "EMAIL_FORMAT"));
        Assert.Equal(3, Builder(42).Generate(5, .5).Count(item => item.IsInvalid));
        Assert.All(Builder(42).Generate(5, 0), item => Assert.False(item.IsInvalid));
        Assert.All(Builder(42).Generate(5), item => Assert.True(item.IsInvalid));
    }

    [Fact]
    public void StreamsFreezeRulesAndRepeatWithTheSameSeed()
    {
        var builder = Builder(42);
        var stream = builder.Stream(12, .5);
        builder.Violate("OTHER", nameof(User.Age), user => user with { Age = 100 }, user => user.Age == 100);
        var first = stream.ToArray();
        var again = stream.ToArray();
        Assert.Equal(first.Select(x => x.Value), again.Select(x => x.Value));
        Assert.Equal(first.Select(x => string.Join(",", x.Violations.Select(v => v.Code))), again.Select(x => string.Join(",", x.Violations.Select(v => v.Code))));
        Assert.Equal(first.Select(x => x.Value), Builder(42).Generate(12, .5).Select(x => x.Value));
        Assert.DoesNotContain(first.SelectMany(x => x.Violations), violation => violation.Code == "OTHER");
    }

    [Fact]
    public void FailedMutationsAndInvalidBaselinesAreBounded()
    {
        var forge = Forge.Create(new ForgeOptions { Seed = 42, MaxAttempts = 2, MaxRows = 10 });
        var builder = forge.Invalid<int>().From(_ => 10).Violate("NEGATIVE", "$", value => value, value => value < 0);
        Assert.Equal("FORGE_INVALID_ATTEMPTS", Assert.Throws<ForgeException>(() => builder.Generate(1)).Code);
        builder.From(_ => -1);
        Assert.Equal("FORGE_INVALID_ATTEMPTS", Assert.Throws<ForgeException>(() => builder.Generate(1, 0)).Code);
        Assert.Throws<ArgumentOutOfRangeException>(() => builder.Generate(11));
        Assert.Throws<ArgumentOutOfRangeException>(() => builder.Generate(1, double.NaN));
        Assert.Throws<ArgumentException>(() => builder.Violate("NEGATIVE", "$", value => -value, value => value < 0));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => builder.Generate(1, 1, cancellation.Token));
    }

    [Fact]
    public void AutomaticBaselineAndMultipleActualViolationsAreSupported()
    {
        var cases = Forge.Create(42).Invalid<int>()
            .Violate("BELOW_ZERO", "$", _ => -10, value => value < 0)
            .Violate("BELOW_MINUS_FIVE", "$", _ => -10, value => value < -5)
            .Generate(2);
        Assert.All(cases, item => Assert.Equal(2, item.Violations.Count));
    }

    private static ForgeInvalidBuilder<User> Builder(long seed) => Forge.Create(seed).Invalid<User>()
        .From(row => new User(row.Int(18, 65), row.Email()))
        .Violate("AGE_RANGE", nameof(User.Age), user => user with { Age = 17 }, user => user.Age < 18 || user.Age > 65)
        .Violate("EMAIL_FORMAT", nameof(User.Email), user => user with { Email = "not-an-email" }, user => !System.Net.Mail.MailAddress.TryCreate(user.Email, out _));

    public sealed record User(int Age, string Email);
}
