namespace Sunmeat.Forge;

/// <summary>Identifies a verified violation of a caller-defined validation rule.</summary>
public sealed record ForgeViolation(string Code, string Member);

/// <summary>A fixture and its verified violations. Validity is relative to registered predicates only.</summary>
public sealed record ForgeTestCase<T>(T Value, IReadOnlyList<ForgeViolation> Violations)
{
    /// <summary>Whether any registered predicate identified a violation.</summary>
    public bool IsInvalid => Violations.Count != 0;
}

public static partial class Forge
{
    /// <summary>Returns scalar boundary fixtures.</summary>
    public static IReadOnlyList<T> EdgeCases<T>() => ForgeFixtures.EdgeCases<T>();

    /// <summary>Starts a negative-test fixture builder.</summary>
    public static ForgeInvalidBuilder<T> Invalid<T>() => Shared.Invalid<T>();
}

public sealed partial class ForgeGenerator
{
    /// <summary>Starts a negative-test fixture builder using this generator's seed and policies.</summary>
    public ForgeInvalidBuilder<T> Invalid<T>() => new(this);
}

/// <summary>Builds labeled positive and negative fixtures using explicit mutations and validation predicates.</summary>
public sealed class ForgeInvalidBuilder<T>
{
    private readonly ForgeGenerator generator;
    private readonly List<Rule> rules = [];
    private Func<ForgeContext, T>? baseline;

    internal ForgeInvalidBuilder(ForgeGenerator generator) => this.generator = generator;

    /// <summary>Supplies a fresh baseline for each attempt instead of automatic object generation.</summary>
    public ForgeInvalidBuilder<T> From(Func<ForgeContext, T> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        baseline = factory;
        return this;
    }

    /// <summary>Registers a mutation and a predicate that returns true exactly when its constraint is violated.</summary>
    public ForgeInvalidBuilder<T> Violate(string code, string member, Func<T, T> mutate, Func<T, bool> isViolation)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(member);
        ArgumentNullException.ThrowIfNull(mutate);
        ArgumentNullException.ThrowIfNull(isViolation);
        if (rules.Any(rule => rule.Violation.Code == code)) throw new ArgumentException("Violation codes must be unique.", nameof(code));
        rules.Add(new(new(code, member), mutate, isViolation));
        return this;
    }

    /// <summary>Materializes labeled fixtures; invalid count is rounded to the nearest integer, midpoint away from zero.</summary>
    public List<ForgeTestCase<T>> Generate(int count, double invalidRatio = 1, CancellationToken cancellationToken = default) =>
        Stream(count, invalidRatio, cancellationToken).ToList();

    /// <summary>Reserves a repeatable lazy stream with an exact rounded invalid count and bounded retries.</summary>
    public IEnumerable<ForgeTestCase<T>> Stream(int count, double invalidRatio = 1, CancellationToken cancellationToken = default)
    {
        generator.CheckCount(count);
        if (!(invalidRatio >= 0 && invalidRatio <= 1)) throw new ArgumentOutOfRangeException(nameof(invalidRatio));
        var invalidCount = (int)Math.Round(count * invalidRatio, MidpointRounding.AwayFromZero);
        var snapshot = rules.ToArray();
        if (snapshot.Length == 0) throw new InvalidOperationException("Register at least one violation predicate.");
        var factory = baseline;
        var registrations = generator.RegistrySnapshot();
        var seed = generator.Reserve();
        return ReadRows();

        IEnumerable<ForgeTestCase<T>> ReadRows()
        {
            var invalidIndex = 0;
            for (var i = 0; i < count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var makeInvalid = (long)(i + 1) * invalidCount / count > (long)i * invalidCount / count;
                var selected = makeInvalid ? snapshot[invalidIndex++ % snapshot.Length] : null;
                for (var attempt = 0; ; attempt++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (attempt == generator.Options.MaxAttempts)
                        throw new ForgeException("FORGE_INVALID_ATTEMPTS", "$", "Unable to produce a verified fixture within the attempt budget.");
                    var context = generator.Context(seed, i, attempt);
                    var value = factory is null
                        ? (T)new ObjectSession(generator.Options, cancellationToken, registrations).Generate(typeof(T), context)!
                        : factory(context);
                    if (snapshot.Any(rule => rule.IsViolation(value))) continue;
                    if (selected is not null)
                    {
                        value = selected.Mutate(value);
                        if (!selected.IsViolation(value)) continue;
                    }
                    var violations = snapshot.Where(rule => rule.IsViolation(value)).Select(rule => rule.Violation).ToArray();
                    yield return new ForgeTestCase<T>(value, Array.AsReadOnly(violations));
                    break;
                }
            }
        }
    }

    private sealed record Rule(ForgeViolation Violation, Func<T, T> Mutate, Func<T, bool> IsViolation);
}
