using System.Linq.Expressions;
using System.Reflection;

namespace Sunmeat.Forge;

internal sealed record MemberRule(string Name, Func<ForgeContext, object?>? Value, string[] Dependencies,
    Func<ForgeContext, bool>? Condition, IEqualityComparer<object?>? Comparer);
internal sealed record RuleSet<T>(IReadOnlyDictionary<string, MemberRule> Members, Func<T, bool>[] Constraints);

/// <summary>Defines typed member generation and whole-row constraints.</summary>
public sealed class ForgeBuilder<T>
{
    private readonly ForgeGenerator generator;
    private readonly Dictionary<string, MemberRule> rules = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Func<T, bool>> constraints = [];

    internal ForgeBuilder(ForgeGenerator generator) => this.generator = generator;

    /// <summary>Selects a public field or property for configuration.</summary>
    public ForgeMemberRule<T, TValue> Rule<TValue>(Expression<Func<T, TValue>> member) => new(this, Selector.Name(member));
    /// <summary>Requires generated rows to satisfy a predicate within the configured attempt budget.</summary>
    public ForgeBuilder<T> Require(Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        constraints.Add(predicate);
        return this;
    }
    /// <summary>Freezes the rule configuration for reuse.</summary>
    public ForgeRuleGenerator<T> Build() => new(generator, new RuleSet<T>(new Dictionary<string, MemberRule>(rules, StringComparer.OrdinalIgnoreCase), [.. constraints]));
    /// <summary>Generates fixtures with the current rules.</summary>
    public List<T> Generate(int count, CancellationToken cancellationToken = default) => Build().Generate(count, cancellationToken);
    internal void Update(string name, Func<MemberRule, MemberRule> transform)
    {
        if (!rules.TryGetValue(name, out var existing)) existing = new(name, null, [], null, null);
        rules[name] = transform(existing);
    }
}

/// <summary>Configures one selected member.</summary>
public sealed class ForgeMemberRule<T, TValue>
{
    private readonly ForgeBuilder<T> owner;
    private readonly string name;
    internal ForgeMemberRule(ForgeBuilder<T> owner, string name) => (this.owner, this.name) = (owner, name);

    /// <summary>Assigns a constant.</summary>
    public ForgeMemberRule<T, TValue> Value(TValue value) => Use(_ => value);
    /// <summary>Uses a trusted custom value factory and optionally reads declared member dependencies.</summary>
    public ForgeMemberRule<T, TValue> Use(Func<ForgeContext, TValue> factory, params Expression<Func<T, object?>>[] dependencies)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(dependencies);
        owner.Update(name, rule => rule with { Value = row => factory(row), Dependencies = dependencies.Select(Selector.Name).ToArray() });
        return this;
    }
    /// <summary>Uses the rule when the predicate holds and automatic generation otherwise.</summary>
    public ForgeMemberRule<T, TValue> When(Func<ForgeContext, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        owner.Update(name, rule => rule with { Condition = predicate });
        return this;
    }
    /// <summary>Reserves distinct member values within one batch or stream enumeration.</summary>
    public ForgeMemberRule<T, TValue> Unique(IEqualityComparer<TValue>? comparer = null)
    {
        owner.Update(name, rule => rule with { Comparer = new BoxedComparer(comparer ?? EqualityComparer<TValue>.Default) });
        return this;
    }
    /// <summary>Continues configuring another member.</summary>
    public ForgeMemberRule<T, TOther> Rule<TOther>(Expression<Func<T, TOther>> member) => owner.Rule(member);
    /// <summary>Continues by adding a whole-row constraint.</summary>
    public ForgeBuilder<T> Require(Func<T, bool> predicate) => owner.Require(predicate);
    /// <summary>Builds a reusable configured generator.</summary>
    public ForgeRuleGenerator<T> Build() => owner.Build();
    /// <summary>Generates a batch using these rules.</summary>
    public List<T> Generate(int count, CancellationToken cancellationToken = default) => owner.Generate(count, cancellationToken);

    private sealed class BoxedComparer(IEqualityComparer<TValue> inner) : IEqualityComparer<object?>
    {
        bool IEqualityComparer<object?>.Equals(object? x, object? y) => x is null || y is null ? x is null && y is null : inner.Equals((TValue)x, (TValue)y);
        public int GetHashCode(object? obj) => obj is null ? 0 : inner.GetHashCode((TValue)obj);
    }
}

/// <summary>Type-safe range and sequence rules.</summary>
public static class ForgeRules
{
    /// <summary>Generates integers within inclusive bounds.</summary>
    public static ForgeMemberRule<T, int> Between<T>(this ForgeMemberRule<T, int> rule, int min, int max) => rule.Use(row => row.Int(min, max));
    /// <summary>Generates decimals within ordered bounds.</summary>
    public static ForgeMemberRule<T, decimal> Between<T>(this ForgeMemberRule<T, decimal> rule, decimal min, decimal max) => rule.Use(row => row.Decimal(min, max));
    /// <summary>Generates dates within inclusive bounds.</summary>
    public static ForgeMemberRule<T, DateOnly> Between<T>(this ForgeMemberRule<T, DateOnly> rule, DateOnly min, DateOnly max) => rule.Use(row => row.Date(min, max));
    /// <summary>Assigns incrementing numeric keys starting at the supplied value.</summary>
    public static ForgeMemberRule<T, int> Sequential<T>(this ForgeMemberRule<T, int> rule, int start = 1) => rule.Use(row => checked(start + (int)row.Index));
    /// <summary>Generates Boolean values with the supplied probability of true.</summary>
    public static ForgeMemberRule<T, bool> Probability<T>(this ForgeMemberRule<T, bool> rule, double probability) => rule.Use(row => row.Bool(probability));
}

/// <summary>A reusable rule set. Each operation takes the next independent operation seed.</summary>
public sealed class ForgeRuleGenerator<T>
{
    private readonly ForgeGenerator generator;
    private readonly RuleSet<T> rules;
    internal ForgeRuleGenerator(ForgeGenerator generator, RuleSet<T> rules) => (this.generator, this.rules) = (generator, rules);
    /// <summary>Generates a single configured value.</summary>
    public T Generate() => Stream(1).Single();
    /// <summary>Generates a bounded batch of configured values.</summary>
    public List<T> Generate(int count, CancellationToken cancellationToken = default) => Stream(count, cancellationToken).ToList();
    /// <summary>Reserves a reproducible lazy stream with independent uniqueness state per enumeration.</summary>
    public IEnumerable<T> Stream(int count, CancellationToken cancellationToken = default) => generator.Rows(count, rules, cancellationToken);
}

internal static class Selector
{
    internal static string Name(LambdaExpression selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        var body = selection.Body is UnaryExpression { NodeType: ExpressionType.Convert } convert ? convert.Operand : selection.Body;
        if (body is MemberExpression member && member.Expression == selection.Parameters[0] &&
            member.Member is PropertyInfo or FieldInfo && !member.Member.IsDefined(typeof(ForgeIgnoreAttribute), inherit: true))
            return member.Member.Name;
        throw new ArgumentException("Select a direct non-ignored public field or property.", nameof(selection));
    }
}
