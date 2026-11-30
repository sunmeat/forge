using System.Security.Cryptography;

namespace Sunmeat.Forge;

/// <summary>Convenience entry points for offline synthetic fixture generation.</summary>
public static partial class Forge
{
    private static readonly Lazy<ForgeGenerator> DefaultGenerator = new(() => new(new ForgeOptions()));
    private static ForgeGenerator Shared => DefaultGenerator.Value;
    /// <summary>The bundled locale tags.</summary>
    public static IReadOnlyList<string> Locales => Sunmeat.Forge.Locales.Tags;
    /// <summary>Creates an independent deterministic or randomly seeded generator.</summary>
    public static ForgeGenerator Create(long? seed = null, string locale = "en-US") => Create(new ForgeOptions { Locale = locale, Seed = seed });
    /// <summary>Creates a generator for a bundled locale.</summary>
    public static ForgeGenerator Create(string localeTag) => Create(locale: localeTag);
    /// <summary>Creates an independent generator with explicit policies.</summary>
    public static ForgeGenerator Create(ForgeOptions options) => new(options);
    /// <summary>Generates one object or scalar using public contracts.</summary>
    public static T Generate<T>() => Shared.Generate<T>();
    /// <summary>Generates a list of independent fixtures.</summary>
    public static List<T> Generate<T>(int count, CancellationToken cancellationToken = default) => Shared.Generate<T>(count, cancellationToken);
    /// <summary>Reserves a lazy bounded fixture stream.</summary>
    public static IEnumerable<T> Stream<T>(int count, CancellationToken cancellationToken = default) => Shared.Stream<T>(count, cancellationToken);
    /// <summary>Generates and saves a bounded dataset in a supported file format.</summary>
    public static void Save<T>(int count, string path, ForgeFormat? format = null, ForgeExportOptions? options = null,
        CancellationToken cancellationToken = default) => ForgeExport.Save(Stream<T>(count, cancellationToken), path, format, options, cancellationToken);
    /// <summary>Writes generated values to mutable public members.</summary>
    public static void Populate<T>(T target) where T : class => Shared.Populate(target);
    /// <summary>Writes only writable public members that are null or empty strings.</summary>
    public static void PopulateMissing<T>(T target) where T : class => Shared.PopulateMissing(target);
    /// <summary>Starts typed generation rules.</summary>
    public static ForgeBuilder<T> For<T>() => Shared.For<T>();
    /// <summary>Starts a related dataset.</summary>
    public static ForgeDatasetBuilder Dataset() => Shared.Dataset();
    /// <summary>Generates a localized full name.</summary>
    public static string FullName() => Shared.FullName();
    /// <summary>Generates an example-domain email address.</summary>
    public static string Email() => Shared.Email();
    /// <summary>Generates a reserved or masked fixture phone number.</summary>
    public static string Phone() => Shared.Phone();
    /// <summary>Generates a fixture city.</summary>
    public static string City() => Shared.Address().City;
    /// <summary>Generates a locale-shaped fixture address.</summary>
    public static ForgeAddress Address() => Shared.Address();
    /// <summary>Generates a locale-shaped company name.</summary>
    public static string CompanyName() => Shared.Sample(row => row.CompanyName());
    /// <summary>Generates a localized fixture product name.</summary>
    public static string ProductName() => Shared.Sample(row => row.ProductName());
    /// <summary>Generates an integer within inclusive bounds.</summary>
    public static int Int(int min = 0, int max = 1000) => Shared.Sample(row => row.Int(min, max));
    /// <summary>Generates a decimal within ordered bounds.</summary>
    public static decimal Decimal(decimal min = 0, decimal max = 1000) => Shared.Sample(row => row.Decimal(min, max));
    /// <summary>Samples a Boolean with the supplied probability.</summary>
    public static bool Bool(double probability = .5) => Shared.Sample(row => row.Bool(probability));
}

/// <summary>An independent generator that allocates a private random sequence to each operation.</summary>
public sealed partial class ForgeGenerator
{
    private readonly LocaleData locale;
    private readonly ulong seed;
    private long operation;

    internal ForgeGenerator(ForgeOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();
        locale = Locales.Get(options.Locale);
        var actual = options.Seed ?? BitConverter.ToInt64(RandomNumberGenerator.GetBytes(sizeof(long)));
        seed = unchecked((ulong)actual);
        Options = options with { Locale = locale.Tag, Seed = actual };
    }
    /// <summary>Effective options including the chosen seed.</summary>
    public ForgeOptions Options { get; }
    /// <summary>Samples a value from a row-local deterministic stream.</summary>
    public T Sample<T>(Func<ForgeContext, T> sample)
    {
        ArgumentNullException.ThrowIfNull(sample);
        return sample(Context(Reserve(), 0));
    }
    /// <summary>Generates a correlated localized synthetic profile.</summary>
    public ForgePerson Person() => Sample(row => row.Person());
    /// <summary>Generates a locale-shaped synthetic address.</summary>
    public ForgeAddress Address() => Sample(row => row.Place());
    /// <summary>Generates a localized name.</summary>
    public string FullName() => Sample(row => row.FullName());
    /// <summary>Generates an example-domain email address.</summary>
    public string Email() => Sample(row => row.Email());
    /// <summary>Generates a reserved or masked phone example.</summary>
    public string Phone() => Sample(row => row.Phone());
    /// <summary>Generates one public-contract fixture.</summary>
    public T Generate<T>() => (T)new ObjectSession(Options, default, RegistrySnapshot()).Generate(typeof(T), Context(Reserve(), 0))!;
    /// <summary>Materializes a bounded batch of public-contract fixtures.</summary>
    public List<T> Generate<T>(int count, CancellationToken cancellationToken = default) => Stream<T>(count, cancellationToken).ToList();
    /// <summary>Reserves a repeatable, lazy stream. Each enumeration starts at its reserved seed.</summary>
    public IEnumerable<T> Stream<T>(int count, CancellationToken cancellationToken = default) => Rows<T>(count, null, cancellationToken);
    /// <summary>Populates writable public members of the existing instance.</summary>
    public void Populate<T>(T target) where T : class => PopulateCore(target, false);
    /// <summary>Populates null or empty string members; default value types are replaced only when explicitly enabled.</summary>
    public void PopulateMissing<T>(T target) where T : class => PopulateCore(target, true);
    /// <summary>Starts rules scoped to a single root type.</summary>
    public ForgeBuilder<T> For<T>() => new(this);
    /// <summary>Starts a bounded related dataset.</summary>
    public ForgeDatasetBuilder Dataset() => new(this);

    internal ulong Reserve() => ForgeContext.Mix(seed ^ unchecked((ulong)Interlocked.Increment(ref operation)));
    internal ForgeContext Context(ulong operationSeed, long index, int attempt = 0) =>
        new(ForgeContext.Mix(operationSeed + (ulong)index * 0x9E3779B97F4A7C15UL + (ulong)attempt * 0xD1B54A32D192ED03UL), index, Options, locale);
    internal void CheckCount(int count, string name = "count")
    {
        if (count < 0 || count > Options.MaxRows) throw new ArgumentOutOfRangeException(name);
    }
    internal IEnumerable<T> Rows<T>(int count, RuleSet<T>? rules, CancellationToken token)
    {
        CheckCount(count);
        var operationSeed = Reserve();
        var registrations = RegistrySnapshot();
        return ReadRows();

        IEnumerable<T> ReadRows()
        {
            var unique = new Dictionary<string, HashSet<object?>>(StringComparer.OrdinalIgnoreCase);
            if (rules is not null)
                foreach (var rule in rules.Members.Values)
                    if (rule.Comparer is not null) unique.Add(rule.Name, new HashSet<object?>(rule.Comparer));
            for (var i = 0; i < count; i++)
            {
                token.ThrowIfCancellationRequested();
                for (var attempt = 0; ; attempt++)
                {
                    if (attempt == Options.MaxAttempts)
                        throw new ForgeException("FORGE_ATTEMPTS", "$", "The uniqueness space or row constraints exhausted the retry budget.");
                    var session = new ObjectSession(Options, token, registrations);
                    var item = (T)session.Generate(typeof(T), Context(operationSeed, i, attempt), memberRules: rules?.Members)!;
                    if (rules is not null && !rules.Constraints.All(check => check(item))) continue;
                    if (unique.Count != 0 && unique.Any(entry => entry.Value.Contains(session.RootValues[entry.Key]))) continue;
                    foreach (var entry in unique) entry.Value.Add(session.RootValues[entry.Key]);
                    yield return item;
                    break;
                }
            }
        }
    }

    private void PopulateCore<T>(T target, bool missing) where T : class
    {
        ArgumentNullException.ThrowIfNull(target);
        new ObjectSession(Options, default, RegistrySnapshot()).Populate(target, Context(Reserve(), 0), missing);
    }
}
