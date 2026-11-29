using System.Linq.Expressions;

namespace Sunmeat.Forge;

/// <summary>Materialized tables generated in dependency order.</summary>
public sealed class ForgeDataset
{
    private readonly IReadOnlyDictionary<Type, object> tables;
    internal IReadOnlyDictionary<Type, object> ReportTables => tables;
    internal ForgeDataset(IReadOnlyDictionary<Type, object> tables) => this.tables = tables;
    /// <summary>Reads an immutable table container in generation order.</summary>
    public IReadOnlyList<T> Table<T>() => tables.TryGetValue(typeof(T), out var rows) ? (IReadOnlyList<T>)rows :
        throw new KeyNotFoundException("The entity type was not registered in this dataset.");
}

/// <summary>Generates related tables with keys selected from existing parent rows.</summary>
public sealed class ForgeDatasetBuilder
{
    private readonly ForgeGenerator generator;
    private readonly Dictionary<Type, TableSpec> tables = [];
    private readonly List<Link> links = [];
    private readonly List<Join> joins = [];
    internal ForgeDatasetBuilder(ForgeGenerator generator) => this.generator = generator;

    /// <summary>Adds one table for a model type.</summary>
    public ForgeDatasetBuilder Entity<T>(int count)
    {
        generator.CheckCount(count);
        if (!tables.TryAdd(typeof(T), new TableSpec(count, values => Array.AsReadOnly(values.Cast<T>().ToArray()))))
            throw new ArgumentException("The entity type is already registered.", nameof(T));
        return this;
    }

    /// <summary>Assigns child foreign keys from a nonempty table of distinct parent keys.</summary>
    public ForgeDatasetBuilder OneToMany<TParent, TChild, TKey>(Func<TParent, TKey> parentKey, Expression<Func<TChild, TKey>> childKey) where TKey : notnull =>
        Add(LinkFor(parentKey, childKey));

    /// <summary>Assigns distinct parent keys to child rows.</summary>
    public ForgeDatasetBuilder OneToOne<TParent, TChild, TKey>(Func<TParent, TKey> parentKey, Expression<Func<TChild, TKey>> childKey) where TKey : notnull =>
        Add(LinkFor(parentKey, childKey) with { Distinct = true });

    /// <summary>Assigns an optional value-type foreign key with an explicit probability of null.</summary>
    public ForgeDatasetBuilder Optional<TParent, TChild, TKey>(Func<TParent, TKey> parentKey, Expression<Func<TChild, TKey?>> childKey,
        double nullProbability = .2) where TKey : struct
    {
        ArgumentNullException.ThrowIfNull(parentKey);
        if (!(nullProbability >= 0 && nullProbability <= 1)) throw new ArgumentOutOfRangeException(nameof(nullProbability));
        return Add(LinkFor<TParent, TChild, TKey?>(row => parentKey(row), childKey) with { Optional = true, NullProbability = nullProbability });
    }

    /// <summary>Fills a registered join entity with distinct pairs of keys from two parent tables.</summary>
    public ForgeDatasetBuilder ManyToMany<TLeft, TRight, TJoin, TLeftKey, TRightKey>(Func<TLeft, TLeftKey> left,
        Func<TRight, TRightKey> right, Expression<Func<TJoin, TLeftKey>> leftKey, Expression<Func<TJoin, TRightKey>> rightKey)
        where TLeftKey : notnull where TRightKey : notnull
    {
        var pair = new Join(LinkFor(left, leftKey), LinkFor(right, rightKey));
        if (pair.Left.Member.Equals(pair.Right.Member, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Join keys must use distinct members.", nameof(rightKey));
        joins.Add(pair);
        return this;
    }

    /// <summary>Builds a bounded dataset and checks all key spaces before assigning them.</summary>
    public ForgeDataset Build(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        generator.CheckCount((int)Math.Min(tables.Values.Sum(table => (long)table.Count), int.MaxValue));
        var all = links.Concat(joins.SelectMany(pair => new[] { pair.Left, pair.Right })).ToArray();
        var names = new HashSet<(Type, string)>();
        foreach (var link in all)
        {
            if (!tables.ContainsKey(link.Parent) || !tables.ContainsKey(link.Child))
                throw Failure("Register the parent and child types before building a relationship.");
            if (!names.Add((link.Child, link.Member.ToUpperInvariant())))
                throw Failure("A foreign key member has multiple relationship definitions.");
        }

        var output = new Dictionary<Type, object>();
        var source = new Dictionary<Type, object[]>();
        var active = new HashSet<Type>();
        var seed = generator.Reserve();
        var registrations = generator.RegistrySnapshot();
        foreach (var type in tables.Keys) Visit(type);
        return new ForgeDataset(output);

        void Visit(Type type)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (source.ContainsKey(type)) return;
            if (!active.Add(type)) throw Failure("Entity relationships contain a dependency cycle.");
            var table = tables[type];
            foreach (var relation in all.Where(link => link.Child == type)) Visit(relation.Parent);
            var rowLinks = links.Where(link => link.Child == type).Select(link => (Link: link, Keys: Keys(link))).ToArray();
            var rowJoins = joins.Where(join => join.Left.Child == type)
                .Select(join => (Join: join, Left: Keys(join.Left), Right: Keys(join.Right))).ToArray();
            foreach (var (link, keys) in rowLinks)
                if (link.Distinct && table.Count > keys.Length || table.Count > 0 && !link.Optional && keys.Length == 0)
                    throw Failure("The number of required child rows exceeds the available parent keys.");
            foreach (var pair in rowJoins)
                if (table.Count > (long)pair.Left.Length * pair.Right.Length)
                    throw Failure("The join row count exceeds the number of distinct key pairs.");
            var rows = new object[table.Count];
            var tableSeed = ForgeContext.Mix(seed + (ulong)source.Count);
            for (var i = 0; i < rows.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var context = generator.Context(tableSeed, i);
                Dictionary<string, object?>? values = null;
                foreach (var (link, keys) in rowLinks)
                {
                    values ??= new(StringComparer.OrdinalIgnoreCase);
                    values.Add(link.Member, link.Optional && (keys.Length == 0 || context.Bool(link.NullProbability)) ? null :
                        keys[link.Distinct ? i : context.Int(0, keys.Length - 1)]);
                }
                foreach (var pair in rowJoins)
                {
                    values ??= new(StringComparer.OrdinalIgnoreCase);
                    values.Add(pair.Join.Left.Member, pair.Left[i % pair.Left.Length]);
                    values.Add(pair.Join.Right.Member, pair.Right[(i / pair.Left.Length + (long)(i % pair.Left.Length)) % pair.Right.Length]);
                }
                rows[i] = new ObjectSession(generator.Options, cancellationToken, registrations).Generate(type, context, overrides: values)!;
                foreach (var (link, _) in rowLinks) VerifyKey(link, values!, rows[i]);
                foreach (var pair in rowJoins)
                {
                    VerifyKey(pair.Join.Left, values!, rows[i]);
                    VerifyKey(pair.Join.Right, values!, rows[i]);
                }
            }
            source.Add(type, rows);
            output.Add(type, table.Freeze(rows));
            active.Remove(type);
        }

        object[] Keys(Link link)
        {
            var seen = new HashSet<object>();
            var keys = source[link.Parent].Select(item =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return link.Key(item);
            }).ToArray();
            if (keys.Any(key => key is null || !seen.Add(key))) throw Failure("Relationship parent keys must be distinct and non-null.");
            return keys;
        }
    }

    private ForgeDatasetBuilder Add(Link link) { links.Add(link); return this; }
    private static Link LinkFor<TParent, TChild, TKey>(Func<TParent, TKey> parentKey, Expression<Func<TChild, TKey>> childKey)
    {
        ArgumentNullException.ThrowIfNull(parentKey);
        var name = Selector.Name(childKey);
        var read = childKey.Compile(preferInterpretation: !System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeCompiled);
        return new Link(typeof(TParent), typeof(TChild), name, row => parentKey((TParent)row)!, row => read((TChild)row));
    }
    private static void VerifyKey(Link link, IReadOnlyDictionary<string, object?> values, object row)
    {
        if (!Equals(values[link.Member], link.ReadForeignKey(row)))
            throw Failure("A child constructor or setter changed the assigned foreign key.");
    }
    private static ForgeException Failure(string message) => new("FORGE_RELATIONSHIP", "$", message);
    private sealed record Link(Type Parent, Type Child, string Member, Func<object, object> Key, Func<object, object?> ReadForeignKey, bool Distinct = false,
        bool Optional = false, double NullProbability = 0);
    private sealed record Join(Link Left, Link Right);
    private sealed record TableSpec(int Count, Func<object[], object> Freeze);
}
