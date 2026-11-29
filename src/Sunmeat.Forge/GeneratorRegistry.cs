using System.Collections.Immutable;
using System.Linq.Expressions;

namespace Sunmeat.Forge;

/// <summary>A reusable custom fixture generator.</summary>
/// <typeparam name="T">The generated value type.</typeparam>
public interface IForgeGenerator<out T>
{
    /// <summary>Generates a value using the current fixture context.</summary>
    T Generate(ForgeContext context);
}

public sealed partial class ForgeGenerator
{
    private readonly object registrationLock = new();
    private GeneratorRegistry registry = GeneratorRegistry.Empty;

    internal GeneratorRegistry RegistrySnapshot() => Volatile.Read(ref registry);

    /// <summary>Registers or replaces a generator for an exact type on this instance.</summary>
    public ForgeGenerator Register<T>(Func<ForgeContext, T> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ValidateRegistrationType(typeof(T));
        lock (registrationLock)
            Volatile.Write(ref registry, registry with { Types = registry.Types.SetItem(typeof(T), row => factory(row)) });
        return this;
    }

    /// <summary>Registers a reusable generator implementation for an exact type.</summary>
    public ForgeGenerator Register<T>(IForgeGenerator<T> generator)
    {
        ArgumentNullException.ThrowIfNull(generator);
        return Register<T>(generator.Generate);
    }

    /// <summary>Registers a factory for a type that requires custom construction.</summary>
    public ForgeGenerator RegisterFactory<T>(Func<ForgeContext, T> factory) => Register(factory);

    /// <summary>Registers a generator for a direct member of an exact model type.</summary>
    public ForgeGenerator RegisterMember<TModel, TValue>(Expression<Func<TModel, TValue>> member, Func<ForgeContext, TValue> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        var name = Selector.Name(member);
        if (!Contract.For(typeof(TModel)).Slots.TryGetValue(name, out var slot) || slot.Type != typeof(TValue))
            throw new ArgumentException("Select a writable or constructor-bound member of the exact value type.", nameof(member));
        ValidateRegistrationType(typeof(TValue));
        var key = (typeof(TModel), name.ToUpperInvariant());
        lock (registrationLock)
            Volatile.Write(ref registry, registry with { Members = registry.Members.SetItem(key, row => factory(row)) });
        return this;
    }

    /// <summary>Registers a string generator for a normalized semantic member name.</summary>
    public ForgeGenerator RegisterSemantic(string name, Func<ForgeContext, string> factory) => RegisterSemantic<string>(name, factory);

    /// <summary>Registers a type-compatible generator for a normalized semantic member name.</summary>
    public ForgeGenerator RegisterSemantic<T>(string name, Func<ForgeContext, T> factory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(factory);
        ValidateRegistrationType(typeof(T));
        var normalized = Scalars.Normalize(name);
        if (normalized.Length == 0) throw new ArgumentException("A semantic name must contain a letter or digit.", nameof(name));
        var key = (normalized, typeof(T));
        lock (registrationLock)
            Volatile.Write(ref registry, registry with { Semantics = registry.Semantics.SetItem(key, row => factory(row)) });
        return this;
    }

    private static void ValidateRegistrationType(Type type)
    {
        if (ObjectSession.Unsupported(Nullable.GetUnderlyingType(type) ?? type))
            throw new ArgumentException("The runtime type is outside the fixture contract.", nameof(type));
    }
}

internal sealed record GeneratorRegistry(
    ImmutableDictionary<Type, Func<ForgeContext, object?>> Types,
    ImmutableDictionary<(Type Owner, string Name), Func<ForgeContext, object?>> Members,
    ImmutableDictionary<(string Name, Type Type), Func<ForgeContext, object?>> Semantics)
{
    internal static GeneratorRegistry Empty { get; } = new(
        ImmutableDictionary<Type, Func<ForgeContext, object?>>.Empty,
        ImmutableDictionary<(Type, string), Func<ForgeContext, object?>>.Empty,
        ImmutableDictionary<(string, Type), Func<ForgeContext, object?>>.Empty);

    internal Func<ForgeContext, object?>? Find(Type requested, Type type, string name, Type? owner)
    {
        if (owner is not null && Members.Count != 0 && Members.TryGetValue((owner, name.ToUpperInvariant()), out var member)) return member;
        if (Semantics.Count != 0 && name.Length != 0)
        {
            var normalized = Scalars.Normalize(name);
            if (Semantics.TryGetValue((normalized, requested), out var semantic) ||
                Semantics.TryGetValue((normalized, type), out semantic)) return semantic;
        }
        return Types.TryGetValue(requested, out var factory) || Types.TryGetValue(type, out factory) ? factory : null;
    }
}
