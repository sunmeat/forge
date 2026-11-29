using AutoFixture;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Sunmeat.Forge;

BenchmarkSwitcher.FromAssembly(typeof(ValueBenchmarks).Assembly).Run(args);

[MemoryDiagnoser]
public class ValueBenchmarks
{
    private readonly ForgeGenerator forge = Forge.Create(42);
    private readonly Random random = new(42);
    [Benchmark(Baseline = true)] public int RandomInteger() => random.Next(0, 1_001);
    [Benchmark] public int ForgeInteger() => forge.Generate<int>();
}

[MemoryDiagnoser]
public class NameBenchmarks
{
    private readonly ForgeGenerator forge = Forge.Create(42);
    private readonly Bogus.Faker bogus = new("en") { Random = new Bogus.Randomizer(42) };
    [Benchmark(Baseline = true)] public string ForgeGivenName() => forge.Sample(row => row.FirstName());
    [Benchmark] public string BogusGivenName() => bogus.Name.FirstName();
    [Benchmark] public string FakerGivenName() => Faker.Name.First();
}

[MemoryDiagnoser]
public class ObjectBenchmarks
{
    private readonly ForgeGenerator forge = Forge.Create(42);
    private readonly Random random = new(42);
    private readonly Fixture fixture = new();
    private ForgeRuleGenerator<Basic> configured = null!;

    [GlobalSetup]
    public void Setup()
    {
        var comparison = new Random(42);
        fixture.Register(() => comparison.Next(0, 1_001));
        fixture.Register(() => comparison.Next(0, 2) == 1);
        configured = forge.For<Basic>().Rule(x => x.Value).Between(0, 1000).Rule(x => x.Enabled).Probability(.5).Build();
        if (ForgeAuto().Value is < 0 or > 1000 || AutoFixtureBasic().Value is < 0 or > 1000)
            throw new InvalidOperationException("All fixtures must produce the same basic shape and ranges.");
    }
    [Benchmark(Baseline = true)] public Basic Manual() => new() { Value = random.Next(0, 1_001), Enabled = random.Next(0, 2) == 1 };
    [Benchmark] public Basic ForgeAuto() => forge.Generate<Basic>();
    [Benchmark] public Basic ForgeConfigured() => configured.Generate();
    [Benchmark] public Basic AutoFixtureBasic() => fixture.Create<Basic>();
}

[MemoryDiagnoser]
public class ShapeBenchmarks
{
    private readonly ForgeGenerator forge = Forge.Create(42, "uk-UA");
    [Benchmark] public ForgePerson Profile() => forge.Person();
    [Benchmark] public User Nested() => forge.Generate<User>();
    [Benchmark]
    public Basic[] FourConcurrentRows()
    {
        var result = new Basic[4];
        Parallel.For(0, result.Length, i => result[i] = forge.Generate<Basic>());
        return result;
    }
    [Benchmark]
    public ForgeDataset Related() => forge.Dataset().Entity<Customer>(100).Entity<Order>(1000)
        .OneToMany((Customer x) => x.Id, (Order x) => x.CustomerId).Build();
}

[MemoryDiagnoser]
public class ScaleBenchmarks
{
    [Params(100, 1_000, 10_000, 100_000, 1_000_000)] public int Count { get; set; }
    private readonly ForgeGenerator forge = Forge.Create(42);
    [Benchmark] public void StreamJsonLines() => ForgeExport.Write(forge.Stream<int>(Count), Stream.Null, ForgeFormat.JsonLines);
}

[MemoryDiagnoser]
public class ColdStartBenchmarks
{
    [Benchmark] public int LocaleCatalog() => Forge.Locales.Count;
    [Benchmark] public Basic FirstObject() => Forge.Create(42).Generate<Basic>();
}

public sealed record Basic { public int Value { get; init; } public bool Enabled { get; init; } }
public sealed record User(int Id, string FullName, string Email, ForgeAddress Address, IReadOnlyList<Basic> Children);
public sealed record Customer(int Id, string Name);
public sealed record Order(int Id, int CustomerId);
