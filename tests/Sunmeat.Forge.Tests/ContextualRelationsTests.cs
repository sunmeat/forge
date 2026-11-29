namespace Sunmeat.Forge.Tests;

public sealed class ContextualRelationsTests
{
    [Fact]
    public void AutomaticOrdersHavePositiveQuantitiesAndExactTotals()
    {
        var forge = Forge.Create(42);
        var rows = forge.Generate<OrderLine>(100);
        Assert.All(rows, row =>
        {
            Assert.InRange(row.Quantity, 1, 20);
            Assert.InRange(row.UnitPrice, 1m, 1000m);
            Assert.Equal(row.Quantity * row.UnitPrice, row.Total);
            Assert.Equal(row.Total, row.Subtotal);
        });
        Assert.Equal(rows.ToArray(), Forge.Create(42).Generate<OrderLine>(100).ToArray());
    }

    [Fact]
    public void ExplicitDependenciesAndRegistryOverridesHavePriority()
    {
        var forge = Forge.Create(42).RegisterMember<OrderLine, decimal>(x => x.UnitPrice, _ => 12.5m);
        var row = forge.For<OrderLine>().Rule(x => x.Quantity).Value(4).Generate();
        Assert.Equal(50m, row.Total);
        Assert.Equal(50m, row.Subtotal);
        var explicitTotal = forge.For<OrderLine>().Rule(x => x.Total).Value(7m).Generate();
        Assert.Equal(7m, explicitTotal.Total);
        forge.RegisterMember<OrderLine, decimal>(x => x.Total, _ => 9m);
        Assert.Equal(9m, forge.Generate<OrderLine>().Total);
    }

    [Fact]
    public void DatesFollowTheirSourceAndHandleExplicitValues()
    {
        var start = new DateOnly(2025, 5, 12);
        var row = Forge.Create(42).For<Shipment>().Rule(x => x.OrderDate).Value(start).Generate();
        Assert.Equal(start, row.OrderDate);
        Assert.InRange(row.ShipDate, start.AddDays(1), start.AddDays(14));
        Assert.InRange(row.DeliveryDate, row.ShipDate.AddDays(1), row.ShipDate.AddDays(14));
        var instant = new DateTimeOffset(2025, 5, 12, 8, 30, 0, TimeSpan.FromHours(2));
        var audit = Forge.Create(42).For<Audit>().Rule(x => x.CreatedAt).Value(instant).Generate();
        Assert.InRange(audit.UpdatedAt, instant.AddDays(1), instant.AddDays(14));
        Assert.Equal(instant.Offset, audit.UpdatedAt.Offset);
        var boundary = Forge.Create(42).For<Shipment>().Rule(x => x.OrderDate).Value(DateOnly.MaxValue).Generate();
        Assert.Equal(DateOnly.MaxValue, boundary.DeliveryDate);
    }

    [Fact]
    public void EmploymentAliasesShareValuesAndAgeUsesExplicitBirthDate()
    {
        var forge = Forge.Create(new ForgeOptions { Seed = 42, Locale = "uk-UA", ReferenceDate = new DateOnly(2025, 6, 1) });
        var row = forge.For<Employee>().Rule(x => x.CompanyName).Value("Fixture Studio")
            .Rule(x => x.BirthDate).Value(new DateOnly(1990, 6, 2)).Generate();
        Assert.Equal("Fixture Studio", row.EmployerName);
        Assert.Equal(row.JobTitle, row.Occupation);
        Assert.Equal(34, row.Age);
    }

    [Fact]
    public void RelationshipsRespectOptOutIgnoredMembersAndCycleDetection()
    {
        var forge = Forge.Create(new ForgeOptions { Seed = 42, EnableContextualRelationships = false });
        var row = forge.For<OrderLine>().Rule(x => x.Quantity).Value(0).Rule(x => x.UnitPrice).Value(12m).Generate();
        Assert.NotEqual(0m, row.Total);
        var ignored = Forge.Create(42).For<MutableLine>().Ignore(x => x.UnitPrice).Generate();
        Assert.Equal(0m, ignored.UnitPrice);
        var error = Assert.Throws<ForgeException>(() => Forge.Create(42).For<OrderLine>()
            .Rule(x => x.Quantity).Compute(ctx => (int)ctx.Get<decimal>(nameof(OrderLine.Total)), x => x.Total).Generate());
        Assert.Equal("FORGE_DEPENDENCY", error.Code);
    }

    public sealed record OrderLine(int Quantity, decimal UnitPrice, decimal Total, decimal Subtotal);
    public sealed record Shipment(DateOnly DeliveryDate, DateOnly ShipDate, DateOnly OrderDate);
    public sealed record Audit(DateTimeOffset UpdatedAt, DateTimeOffset CreatedAt);
    public sealed record Employee(string CompanyName, string EmployerName, string JobTitle, string Occupation, DateOnly BirthDate, int Age);
    public sealed class MutableLine
    {
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Total { get; set; }
    }
}
