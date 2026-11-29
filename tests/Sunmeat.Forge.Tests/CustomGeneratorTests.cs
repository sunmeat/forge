namespace Sunmeat.Forge.Tests;

public sealed class CustomGeneratorTests
{
    [Fact]
    public void FactoriesGenerateRootNestedCollectionAndPopulationValues()
    {
        var forge = Forge.Create(42).RegisterFactory<Money>(row => new Money(row.Decimal(10, 20), "EUR"));
        Assert.Equal("EUR", forge.Generate<Money>().Currency);
        var invoice = forge.Generate<Invoice>();
        Assert.Equal("EUR", invoice.Total.Currency);
        Assert.NotEmpty(invoice.Items);
        Assert.All(invoice.Items, item => Assert.Equal("EUR", item.Currency));
        var target = new MutableInvoice();
        forge.PopulateMissing(target);
        Assert.NotNull(target.Total);
        Assert.Equal("EUR", target.Total.Currency);
        Assert.All(forge.Generate<Money>(3), item => Assert.InRange(item.Amount, 10m, 20m));
    }

    [Fact]
    public void MemberSemanticAndTypeRegistrationsRespectPrecedenceAndIsolation()
    {
        var forge = Forge.Create(42)
            .Register<string>(_ => "type")
            .RegisterSemantic("nick_name", _ => "semantic")
            .RegisterSemantic<int>("Age", _ => 33)
            .RegisterMember<Profile, string>(x => x.NickName, _ => "member");
        var profile = forge.Generate<Profile>();
        Assert.Equal("member", profile.NickName);
        Assert.Equal("type", profile.Label);
        Assert.Equal(33, profile.Age);
        Assert.Equal("semantic", forge.Generate<OtherProfile>().Nickname);
        Assert.NotEqual("semantic", Forge.Create(42).Generate<OtherProfile>().Nickname);
        Assert.NotEqual("type", Forge.Create(42).Generate<string>());
        var configured = forge.For<Profile>().Rule(x => x.NickName).Value("explicit").Build().Generate();
        Assert.Equal("explicit", configured.NickName);
    }

    [Fact]
    public void StreamsCaptureRegistrationsAndReusableGeneratorsRemainDeterministic()
    {
        var forge = Forge.Create(42).Register<int>(new ConstantGenerator());
        var stream = forge.Stream<int>(3);
        forge.Register<int>(_ => 99);
        Assert.All(stream, value => Assert.Equal(42, value));
        Assert.Equal(stream.ToArray(), stream.ToArray());
        Assert.Equal(99, forge.Generate<int>());
        var first = Forge.Create(77).RegisterFactory<Money>(row => new Money(row.Decimal(10, 20), "EUR"));
        var second = Forge.Create(77).RegisterFactory<Money>(row => new Money(row.Decimal(10, 20), "EUR"));
        Assert.Equal(first.Generate<Money>(3).Select(x => x.Amount), second.Generate<Money>(3).Select(x => x.Amount));
    }

    [Fact]
    public void RelationshipKeysAndExplicitRootRulesAreNotReplacedByFactories()
    {
        var forge = Forge.Create(42)
            .RegisterFactory<Order>(_ => new Order(-1, -1))
            .RegisterMember<Customer, int>(x => x.Id, row => checked((int)row.Index + 100));
        Assert.Equal(-1, forge.Generate<Order>().Id);
        Assert.Equal(8, forge.For<Order>().Rule(x => x.Id).Value(8).Build().Generate().Id);
        var dataset = forge.Dataset().Entity<Customer>(3).Entity<Order>(5)
            .OneToMany((Customer x) => x.Id, (Order x) => x.CustomerId).Build();
        var keys = dataset.Table<Customer>().Select(x => x.Id).ToArray();
        Assert.All(dataset.Table<Order>(), row => Assert.Contains(row.CustomerId, keys));
    }

    [Fact]
    public void InvalidRegistrationAndNullResultsFailClearly()
    {
        var forge = Forge.Create(42);
        Assert.Throws<ArgumentException>(() => forge.RegisterSemantic("!!!", _ => "invalid"));
        Assert.Throws<ArgumentException>(() => forge.RegisterMember<Profile, object>(x => x.Age, _ => new object()));
        forge.Register<string>(_ => null!);
        Assert.Equal("FORGE_GENERATOR_VALUE", Assert.Throws<ForgeException>(() => forge.Generate<string>()).Code);
        forge.Register<int?>(_ => null);
        Assert.Null(forge.Generate<int?>());
    }

    public sealed class Money(decimal amount, string currency)
    {
        public decimal Amount { get; } = amount;
        public string Currency { get; } = currency;
    }
    public sealed record Invoice(Money Total, List<Money> Items);
    public sealed class MutableInvoice
    {
        public Money? Total { get; set; }
    }
    public sealed record Profile(string NickName, string Label, int Age);
    public sealed record OtherProfile(string Nickname);
    public sealed record Customer(int Id);
    public sealed record Order(int Id, int CustomerId);
    private sealed class ConstantGenerator : IForgeGenerator<int>
    {
        public int Generate(ForgeContext context) => 42;
    }
}
