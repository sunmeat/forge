namespace Sunmeat.Forge;

/// <summary>Controls locale, reproducibility and generation budgets.</summary>
public sealed record ForgeOptions
{
    /// <summary>The BCP 47 tag of a bundled locale.</summary>
    public string Locale { get; init; } = "en-US";
    /// <summary>The seed. An unspecified seed is sampled once when a generator is created.</summary>
    public long? Seed { get; init; }
    /// <summary>The date used for ages and relative dates. Defaults to a fixed date.</summary>
    public DateOnly ReferenceDate { get; init; } = new(2025, 1, 1);
    /// <summary>The greatest nested value depth.</summary>
    public int MaxDepth { get; init; } = 12;
    /// <summary>The greatest number of value visits per generated row.</summary>
    public int MaxNodes { get; init; } = 4_096;
    /// <summary>The greatest number of items in any generated nested collection.</summary>
    public int MaxCollectionSize { get; init; } = 32;
    /// <summary>The greatest number of rows in a generated batch, stream or related dataset.</summary>
    public int MaxRows { get; init; } = 1_000_000;
    /// <summary>The greatest number of deterministic attempts to produce a valid row.</summary>
    public int MaxAttempts { get; init; } = 64;

    /// <summary>Allows PopulateMissing to replace default values of non-nullable value types. Disabled by default.</summary>
    public bool TreatDefaultValuesAsMissing { get; init; }

    /// <summary>Enables conservative automatic relationships between members of a generated object.</summary>
    public bool EnableContextualRelationships { get; init; } = true;

    internal void Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Locale);
        if (ReferenceDate.Year < 150 || ReferenceDate.Year > 9997)
            throw new ArgumentOutOfRangeException(nameof(ReferenceDate));
        ArgumentOutOfRangeException.ThrowIfLessThan(MaxDepth, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(MaxDepth, 64);
        ArgumentOutOfRangeException.ThrowIfLessThan(MaxNodes, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(MaxNodes, 1_000_000);
        ArgumentOutOfRangeException.ThrowIfNegative(MaxCollectionSize);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(MaxCollectionSize, 10_000);
        ArgumentOutOfRangeException.ThrowIfNegative(MaxRows);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(MaxRows, 10_000_000);
        ArgumentOutOfRangeException.ThrowIfLessThan(MaxAttempts, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(MaxAttempts, 1_000);
    }
}

/// <summary>Excludes a member from automatic fixture generation.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, Inherited = true)]
public sealed class ForgeIgnoreAttribute : Attribute;

/// <summary>A bounded generation or contract failure with a stable code and member path.</summary>
public sealed class ForgeException : InvalidOperationException
{
    internal ForgeException(string code, string path, string message) : base(message) => (Code, Path) = (code, path);
    /// <summary>A stable machine-readable error code.</summary>
    public string Code { get; }
    /// <summary>The affected generation path.</summary>
    public string Path { get; }
}
