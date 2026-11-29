using System.Collections;
using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Sunmeat.Forge;

internal sealed class ObjectSession(ForgeOptions options, CancellationToken token, GeneratorRegistry registry)
{
    private HashSet<Type>? active;
    private int nodes;
    internal IReadOnlyDictionary<string, object?> RootValues { get; private set; } = ForgeContext.EmptyFields;

    internal object? Generate(Type type, ForgeContext context, string path = "$", int depth = 0, bool canBeNull = false,
        string name = "", string owner = "", IReadOnlyDictionary<string, MemberRule>? memberRules = null,
        IReadOnlyDictionary<string, object?>? overrides = null, Type? ownerType = null, Func<(bool Found, object? Value)>? contextual = null)
    {
        token.ThrowIfCancellationRequested();
        if (++nodes > options.MaxNodes || depth > options.MaxDepth)
            throw Error("FORGE_LIMIT", path, "Generation exceeded the depth or node budget.");
        var requested = type;
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (Unsupported(type)) throw Error("FORGE_TYPE", path, "The runtime type is outside the fixture contract.");
        var configured = memberRules?.Count > 0 || overrides?.Count > 0;
        if (!configured && registry.Find(requested, type, name, ownerType) is { } factory)
        {
            var value = factory(context);
            if (value is null ? !canBeNull && Nullable.GetUnderlyingType(requested) is null : !type.IsInstanceOfType(value))
                throw Error("FORGE_GENERATOR_VALUE", path, "The registered generator returned a value outside the target contract.");
            return value;
        }
        if (!configured && contextual is not null && contextual() is { Found: true } related) return related.Value;
        if ((!configured || type != typeof(ForgePerson) && type != typeof(ForgeAddress)) && Scalars.TryGenerate(type, name, owner, context, out var scalar))
        {
            if (configured) throw Error("FORGE_MEMBER", path, "A scalar does not accept member generation rules.");
            return scalar;
        }
        if (Collection(type, context, path, depth, out var collection))
        {
            if (configured) throw Error("FORGE_MEMBER", path, "A collection does not accept member generation rules.");
            return collection;
        }
        if (type.IsInterface || type.IsAbstract || typeof(IEnumerable).IsAssignableFrom(type))
            throw Error("FORGE_TYPE", path, "A supported concrete public contract is required.");
        var stack = active ??= [];
        if (!stack.Add(type))
        {
            if (canBeNull) return null;
            throw Error("FORGE_CYCLE", path, "A required member introduces a recursive contract.");
        }
        try { return Construct(type, context, path, depth, memberRules, overrides); }
        finally { stack.Remove(type); }
    }

    internal void Populate(object target, ForgeContext context, bool missing)
    {
        var type = target.GetType();
        if (Unsupported(type) || type.IsValueType || typeof(IEnumerable).IsAssignableFrom(type))
            throw Error("FORGE_TYPE", "$", "Population requires a mutable public object.");
        (active ??= []).Add(type);
        var pending = new List<(Contract.Member Member, object? Value)>();
        foreach (var member in Contract.For(type).Members)
        {
            if (member.Ignored || !member.CanWrite || member.InitOnly || missing && (!member.CanRead || !IsMissing(member.Read(target), member.Type)))
                continue;
            pending.Add((member, Generate(member.Type, context, "$" + "." + member.Name, 1, member.Nullable, member.Name, type.Name, ownerType: type)));
        }
        foreach (var item in pending) item.Member.Write(target, item.Value, "$." + item.Member.Name);
    }

    private object Construct(Type type, ForgeContext context, string path, int depth, IReadOnlyDictionary<string, MemberRule>? rules,
        IReadOnlyDictionary<string, object?>? overrides)
    {
        var contract = Contract.For(type);
        var constructor = contract.Constructor;
        if (constructor is null && !type.IsValueType)
            throw Error("FORGE_CONSTRUCTOR", path, "No public constructor has a supported parameter contract.");
        var slots = contract.Slots;
        if (rules is not null) ValidateKeys(rules.Keys);
        if (overrides is not null) ValidateKeys(overrides.Keys);
        var ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (rules is not null)
            foreach (var rule in rules.Values)
            {
                var at = path + "." + rule.Name;
                if (rule.Fallback is not null && rule.Condition is null)
                    throw Error("FORGE_MEMBER", at, "An alternative generator requires a condition.");
                if (rule.NullChance > 0 && !slots[rule.Name].Nullable)
                    throw Error("FORGE_MEMBER_VALUE", at, "A non-nullable member cannot have a positive null probability.");
                if (!rule.Ignored) continue;
                var member = contract.Members.FirstOrDefault(item => item.Name.Equals(rule.Name, StringComparison.OrdinalIgnoreCase));
                if (member is null || !member.CanWrite || member.Required || constructor?.Parameters.Contains(rule.Name) == true ||
                    overrides?.ContainsKey(rule.Name) == true || rule.Value is not null || rule.Condition is not null || rule.Fallback is not null ||
                    rule.Comparer is not null || rule.NullChance is not null)
                    throw Error("FORGE_MEMBER", at, "Ignore requires a non-required writable member without constructor binding or other rules.");
                ignored.Add(rule.Name);
            }
        var values = new Dictionary<string, object?>(slots.Count, StringComparer.OrdinalIgnoreCase);
        var resolving = rules?.Count > 0 || options.EnableContextualRelationships ? new HashSet<string>(StringComparer.OrdinalIgnoreCase) : null;
        foreach (var slot in slots.Values)
            if (!ignored.Contains(slot.Name)) GetValue(slot.Name);
        if (depth == 0) RootValues = values;
        object result;
        try
        {
            if (constructor is null) result = Activator.CreateInstance(type)!;
            else
            {
                var arguments = constructor.Arguments.Length == 0 ? Array.Empty<object?>() : new object?[constructor.Arguments.Length];
                for (var i = 0; i < arguments.Length; i++)
                {
                    var parameter = constructor.Arguments[i];
                    arguments[i] = parameter.Ignored ? parameter.Info.DefaultValue : values[parameter.Name];
                }
                result = constructor.Info.Invoke(arguments);
            }
        }
        catch (TargetInvocationException)
        {
            throw Error("FORGE_CONSTRUCTOR", path, "The public constructor rejected the generated arguments.");
        }
        foreach (var member in contract.Members)
        {
            if (member.Required && (member.Ignored || !member.CanWrite) && constructor?.SetsRequired != true)
                throw Error("FORGE_REQUIRED", path + "." + member.Name, "A required member cannot be populated.");
            if (!member.Ignored && !ignored.Contains(member.Name) && member.CanWrite && constructor?.Parameters.Contains(member.Name) != true)
                member.Write(result, values[member.Name], path + "." + member.Name);
        }
        return result;

        void ValidateKeys(IEnumerable<string> names)
        {
            foreach (var name in names)
                if (!slots.ContainsKey(name)) throw Error("FORGE_MEMBER", path + "." + name, "The member is neither writable nor bound to a constructor.");
        }

        void GetValue(string name)
        {
            if (values.ContainsKey(name)) return;
            var at = path + "." + name;
            if (ignored.Contains(name)) throw Error("FORGE_DEPENDENCY", at, "An ignored member cannot be a generation dependency.");
            if (resolving?.Add(name) == false) throw Error("FORGE_DEPENDENCY", at, "Member dependencies contain a cycle.");
            if (!slots.TryGetValue(name, out var slot)) throw Error("FORGE_DEPENDENCY", at, "The dependency cannot be generated.");
            object? value;
            if (overrides is not null && overrides.TryGetValue(name, out var supplied)) value = supplied;
            else if (rules is not null && rules.TryGetValue(name, out var rule) &&
                (rule.Value is not null || rule.Condition is not null || rule.NullChance is not null))
            {
                foreach (var dependency in rule.Dependencies) GetValue(dependency);
                foreach (var dependency in rule.ConditionDependencies ?? []) GetValue(dependency);
                foreach (var dependency in rule.FallbackDependencies ?? []) GetValue(dependency);
                var local = context.Child(values);
                if (rule.NullChance is double chance && local.Bool(chance)) value = null;
                else if (rule.Condition?.Invoke(local) == false) value = rule.Fallback is null ? Default() : rule.Fallback(local);
                else value = rule.Value is null ? Default() : rule.Value(local);
            }
            else value = Default();
            if (value is null ? !slot.Nullable : !(Nullable.GetUnderlyingType(slot.Type) ?? slot.Type).IsInstanceOfType(value))
                throw Error("FORGE_MEMBER_VALUE", at, "The generated member value does not satisfy the target contract.");
            values[name] = value;
            resolving?.Remove(name);

            object? Default()
            {
                var key = Scalars.Normalize(slot.Name);
                var scalarType = Nullable.GetUnderlyingType(slot.Type) ?? slot.Type;
                Func<(bool Found, object? Value)>? related = options.EnableContextualRelationships && ContextualRelations.MayResolve(key, scalarType)
                    ? () => ContextualRelations.Resolve(key, scalarType, slots, ignored, Read, context) : null;
                return Generate(slot.Type, context, at, depth + 1, slot.Nullable, slot.Name, type.Name, ownerType: type, contextual: related);
            }

            object? Read(string dependency)
            {
                GetValue(dependency);
                return values[dependency];
            }
        }
    }

    private bool Collection(Type type, ForgeContext context, string path, int depth, out object? result)
    {
        if (type.IsArray && type.GetArrayRank() == 1 && type.IsSZArray)
        {
            var element = type.GetElementType()!;
            var data = Array.CreateInstance(element, Count(element));
            for (var i = 0; i < data.Length; i++) data.SetValue(Item(element, i), i);
            result = data;
            return true;
        }
        if (type.IsGenericType)
        {
            var definition = type.GetGenericTypeDefinition();
            var arguments = type.GenericTypeArguments;
            if (definition == typeof(Dictionary<,>) || definition == typeof(IDictionary<,>) || definition == typeof(IReadOnlyDictionary<,>))
            {
                var data = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(arguments))!;
                var count = Count(arguments[1]);
                for (var i = 0; i < count; i++)
                {
                    var inserted = false;
                    for (var attempt = 0; attempt < options.MaxAttempts; attempt++)
                    {
                        var key = Item(arguments[0], i);
                        if (key is null || data.Contains(key)) continue;
                        data.Add(key, Item(arguments[1], i));
                        inserted = true;
                        break;
                    }
                    if (!inserted) throw Error("FORGE_ATTEMPTS", path, "The dictionary key space exhausted the retry budget.");
                }
                result = data;
                return true;
            }
            if (definition == typeof(List<>) || definition == typeof(IList<>) || definition == typeof(ICollection<>) ||
                definition == typeof(IReadOnlyList<>) || definition == typeof(IReadOnlyCollection<>) || definition == typeof(IEnumerable<>) ||
                definition == typeof(HashSet<>) || definition == typeof(ISet<>) || definition == typeof(IReadOnlySet<>) ||
                definition == typeof(ImmutableArray<>) || definition == typeof(ImmutableList<>) || definition == typeof(IImmutableList<>))
            {
                var item = arguments[0];
                var data = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(item))!;
                var count = Count(item);
                for (var i = 0; i < count; i++) data.Add(Item(item, i));
                if (definition == typeof(HashSet<>) || definition == typeof(ISet<>) || definition == typeof(IReadOnlySet<>))
                    result = Activator.CreateInstance(typeof(HashSet<>).MakeGenericType(item), data)!;
                else if (definition == typeof(ImmutableArray<>) || definition == typeof(ImmutableList<>) || definition == typeof(IImmutableList<>))
                    result = MakeImmutable.MakeGenericMethod(item).Invoke(null, [data, definition == typeof(ImmutableArray<>)])!;
                else result = data;
                return true;
            }
        }
        result = null;
        return false;

        int Count(Type item) => active?.Contains(item) == true || options.MaxCollectionSize == 0 ? 0 : context.Int(1, Math.Min(4, options.MaxCollectionSize));
        object? Item(Type item, int i) => Generate(item, context.Child(ForgeContext.EmptyFields), path + ForgeContext.I($"[{i}]"), depth + 1);
    }

    private static readonly MethodInfo MakeImmutable = typeof(ObjectSession).GetMethod(nameof(Immutable), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static object Immutable<T>(IEnumerable<T> data, bool array) => array ? data.ToImmutableArray() : data.ToImmutableList();
    private bool IsMissing(object? value, Type type) => value is null or "" ||
        options.TreatDefaultValuesAsMissing && type.IsValueType && Nullable.GetUnderlyingType(type) is null &&
        Equals(value, Activator.CreateInstance(type));
    internal static bool Unsupported(Type type) => type == typeof(Type) || type == typeof(CancellationToken) || type == typeof(ValueTask) ||
        type.IsPointer || type.IsFunctionPointer || type.IsByRef || type.IsByRefLike || type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ValueTask<>) ||
        typeof(Delegate).IsAssignableFrom(type) || typeof(Stream).IsAssignableFrom(type) || typeof(Task).IsAssignableFrom(type) ||
        typeof(MemberInfo).IsAssignableFrom(type) || typeof(System.Runtime.InteropServices.SafeHandle).IsAssignableFrom(type) ||
        typeof(Thread).IsAssignableFrom(type) || typeof(CancellationTokenSource).IsAssignableFrom(type);
    internal static ForgeException Error(string code, string path, string message) => new(code, path, message);
}

internal sealed class Contract
{
    private static readonly ConditionalWeakTable<Type, Contract> Cache = new();
    internal static Contract For(Type type) => Cache.GetValue(type, static value => new Contract(value));
    internal Member[] Members { get; }
    internal Construction? Constructor { get; }
    internal IReadOnlyDictionary<string, Slot> Slots { get; }

    private Contract(Type type)
    {
        var nullable = new NullabilityInfoContext();
        var members = new Dictionary<string, Member>(StringComparer.OrdinalIgnoreCase);
        for (var current = type; current is not null; current = current.BaseType)
            foreach (var item in current.GetMembers(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance).OrderBy(x => x.Name, StringComparer.Ordinal))
            {
                if (item is PropertyInfo property && property.GetIndexParameters().Length == 0)
                    members.TryAdd(item.Name, new(item, property.PropertyType, property.GetMethod?.IsPublic == true,
                        property.SetMethod?.IsPublic == true, IsNullable(property.PropertyType, nullable.Create(property).WriteState),
                        property.SetMethod?.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)) == true));
                else if (item is FieldInfo field)
                    members.TryAdd(item.Name, new(item, field.FieldType, true, !field.IsInitOnly, IsNullable(field.FieldType, nullable.Create(field).WriteState), false));
            }
        Members = members.Values.OrderBy(x => x.Name, StringComparer.Ordinal).ToArray();
        var available = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Select(ctor => new Construction(ctor, ctor.GetParameters().Select(p =>
            new Argument(p, p.Name ?? "", IsNullable(p.ParameterType, nullable.Create(p).ReadState),
                p.IsDefined(typeof(ForgeIgnoreAttribute), inherit: true) || p.Name is not null && members.TryGetValue(p.Name, out var member) && member.Ignored)).ToArray()))
            .Where(ctor => ctor.Arguments.All(p => p.Ignored ? p.Info.HasDefaultValue : !ObjectSession.Unsupported(p.Info.ParameterType)))
            .OrderByDescending(ctor => ctor.Arguments.Count(p => !p.Ignored && members.ContainsKey(p.Name)))
            .ThenByDescending(ctor => ctor.Arguments.Length).ThenBy(ctor => ctor.Info.ToString(), StringComparer.Ordinal).ToArray();
        Constructor = available.FirstOrDefault();
        var slots = new Dictionary<string, Slot>(StringComparer.OrdinalIgnoreCase);
        foreach (var member in Members)
            if (!member.Ignored && member.CanWrite)
                slots.Add(member.Name, new Slot(member.Name, member.Type, member.Nullable));
        if (Constructor is not null)
            foreach (var parameter in Constructor.Arguments)
                if (!parameter.Ignored) slots[parameter.Name] = new Slot(parameter.Name, parameter.Info.ParameterType, parameter.Nullable);
        Slots = slots;
    }

    private static bool IsNullable(Type type, NullabilityState state) => Nullable.GetUnderlyingType(type) is not null || !type.IsValueType && state != NullabilityState.NotNull;
    internal sealed record Slot(string Name, Type Type, bool Nullable);
    internal sealed record Argument(ParameterInfo Info, string Name, bool Nullable, bool Ignored);
    internal sealed class Construction(ConstructorInfo info, Argument[] args)
    {
        internal ConstructorInfo Info { get; } = info;
        internal Argument[] Arguments { get; } = args;
        internal HashSet<string> Parameters { get; } = new(args.Select(arg => arg.Name), StringComparer.OrdinalIgnoreCase);
        internal bool SetsRequired => Info.IsDefined(typeof(System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute));
    }
    internal sealed record Member(MemberInfo Info, Type Type, bool CanRead, bool CanWrite, bool Nullable, bool InitOnly)
    {
        internal string Name => Info.Name;
        internal bool Ignored { get; } = Info.IsDefined(typeof(ForgeIgnoreAttribute), inherit: true);
        internal bool Required { get; } = Info.IsDefined(typeof(RequiredMemberAttribute), inherit: true);
        internal object? Read(object instance)
        {
            try { return Info is PropertyInfo property ? property.GetValue(instance) : ((FieldInfo)Info).GetValue(instance); }
            catch (TargetInvocationException) { throw ObjectSession.Error("FORGE_GETTER", "$." + Name, "A public getter failed."); }
        }
        internal void Write(object instance, object? value, string path)
        {
            try
            {
                if (Info is PropertyInfo property) property.SetValue(instance, value);
                else ((FieldInfo)Info).SetValue(instance, value);
            }
            catch (TargetInvocationException) { throw ObjectSession.Error("FORGE_SETTER", path, "A public setter failed."); }
        }
    }
}
