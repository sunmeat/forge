using static Sunmeat.Forge.ForgeScenarios;

namespace Sunmeat.Forge.Tests;

public sealed class ScenarioTests
{
    [Fact]
    public void StoreKeysPricesAndOrderTotalsMatch()
    {
        var data = Forge.Create(42, "uk-UA").Scenarios().ECommerce(5, 8, 20, 3);
        var customers = data.Table<Customer>().ToDictionary(x => x.Id);
        var products = data.Table<StoreProduct>().ToDictionary(x => x.Id);
        var orders = data.Table<StoreOrder>().ToDictionary(x => x.Id);
        var lines = data.Table<OrderLine>();
        Assert.Equal(60, lines.Count);
        Assert.Equal(8, products.Values.Select(x => x.Sku).Distinct().Count());
        Assert.All(lines, line =>
        {
            Assert.True(orders.ContainsKey(line.OrderId));
            Assert.Equal(products[line.ProductId].Price, line.UnitPrice);
            Assert.Equal(line.Quantity * line.UnitPrice, line.Total);
        });
        Assert.All(orders.Values, order =>
        {
            Assert.True(customers.ContainsKey(order.CustomerId));
            var own = lines.Where(x => x.OrderId == order.Id).ToArray();
            Assert.Equal(3, own.Length);
            Assert.Equal(own.Sum(x => x.Total), order.Total);
            Assert.Equal("UAH", order.CurrencyCode);
        });
        Assert.Equal(lines.ToArray(), Forge.Create(42, "uk-UA").Scenarios().ECommerce(5, 8, 20, 3).Table<OrderLine>().ToArray());
    }

    [Fact]
    public void UniversityUsesUniqueEnrollmentPairsAndExistingKeys()
    {
        var data = Forge.Create(42).Scenarios().University(4, 2, 3, 12);
        var students = data.Table<Student>().Select(x => x.Id).ToHashSet();
        var teachers = data.Table<Instructor>().Select(x => x.Id).ToHashSet();
        var courses = data.Table<Course>().Select(x => x.Id).ToHashSet();
        var enrollments = data.Table<Enrollment>();
        Assert.Equal(12, enrollments.Select(x => (x.StudentId, x.CourseId)).Distinct().Count());
        Assert.All(data.Table<Course>(), course => Assert.Contains(course.InstructorId, teachers));
        Assert.All(enrollments, row =>
        {
            Assert.Contains(row.StudentId, students);
            Assert.Contains(row.CourseId, courses);
            Assert.InRange(row.Grade, 0, 100);
        });
    }

    [Fact]
    public void LibraryAndBlogRespectChronologyAndForeignKeys()
    {
        var forge = Forge.Create(42);
        var library = forge.Scenarios().Library(5, 8, 20);
        var books = library.Table<LibraryBook>().Select(x => x.Id).ToHashSet();
        var members = library.Table<LibraryMember>().Select(x => x.Id).ToHashSet();
        Assert.All(library.Table<Loan>(), loan =>
        {
            Assert.Contains(loan.BookId, books);
            Assert.Contains(loan.MemberId, members);
            Assert.Equal(loan.BorrowedDate.AddDays(14), loan.DueDate);
            if (loan.ReturnedDate is DateOnly returned) Assert.InRange(returned, loan.BorrowedDate, forge.Options.ReferenceDate);
        });
        var blog = forge.Scenarios().Blog(3, 8, 20);
        var authors = blog.Table<BlogAuthor>().Select(x => x.Id).ToHashSet();
        var posts = blog.Table<BlogPost>().ToDictionary(x => x.Id);
        Assert.All(posts.Values, post => Assert.Contains(post.AuthorId, authors));
        Assert.All(blog.Table<BlogComment>(), comment =>
        {
            Assert.Contains(comment.AuthorId, authors);
            Assert.InRange(comment.CreatedDate, posts[comment.PostId].PublishedDate, forge.Options.ReferenceDate);
        });
    }

    [Fact]
    public void PayrollMatchesEmployeeSalaryAndDepartment()
    {
        var data = Forge.Create(42).Scenarios().HumanResources(3, 20);
        var departments = data.Table<Department>().Select(x => x.Id).ToHashSet();
        var employees = data.Table<Employee>().ToDictionary(x => x.Id);
        Assert.All(employees.Values, employee => Assert.Contains(employee.DepartmentId, departments));
        var payroll = data.Table<Payroll>();
        Assert.Equal(20, payroll.Select(x => x.EmployeeId).Distinct().Count());
        Assert.All(payroll, row =>
        {
            Assert.Equal(employees[row.EmployeeId].MonthlySalary, row.GrossAmount);
            Assert.Equal(employees[row.EmployeeId].CurrencyCode, row.CurrencyCode);
        });
    }

    [Fact]
    public void InventoryBalancesAreDerivedFromLedgerAndKeysAreValid()
    {
        var data = Forge.Create(42).Scenarios().Inventory(3, 4, 12);
        var warehouses = data.Table<Warehouse>().Select(x => x.Id).ToHashSet();
        var products = data.Table<InventoryProduct>().Select(x => x.Id).ToHashSet();
        var positions = data.Table<StockPosition>();
        var movements = data.Table<StockMovement>();
        Assert.Equal(24, movements.Count);
        Assert.Equal(12, positions.Select(x => (x.WarehouseId, x.ProductId)).Distinct().Count());
        Assert.All(positions, position =>
        {
            Assert.Contains(position.WarehouseId, warehouses);
            Assert.Contains(position.ProductId, products);
            var ledger = movements.Where(x => x.StockPositionId == position.Id).OrderBy(x => x.MovementDate).ToArray();
            Assert.Equal(2, ledger.Length);
            Assert.True(ledger[0].QuantityDelta > 0);
            Assert.True(ledger[1].QuantityDelta < 0);
            Assert.All(ledger, row =>
            {
                Assert.Equal(position.WarehouseId, row.WarehouseId);
                Assert.Equal(position.ProductId, row.ProductId);
            });
            Assert.Equal(ledger.Sum(x => x.QuantityDelta), position.QuantityOnHand);
            Assert.True(position.QuantityOnHand >= 0);
        });
    }

    [Fact]
    public void ScenariosValidateCombinedBudgetsAndAllowEmptyTables()
    {
        var scenarios = Forge.Create(new ForgeOptions { Seed = 42, MaxRows = 10 }).Scenarios();
        Assert.Empty(scenarios.ECommerce(0, 0, 0, 0).Table<StoreOrder>());
        Assert.Empty(scenarios.University(0, 0, 0, 0).Table<Enrollment>());
        Assert.Empty(scenarios.Inventory(0, 0, 0).Table<StockMovement>());
        Assert.Throws<ArgumentOutOfRangeException>(() => scenarios.ECommerce(0, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => scenarios.University(2, 1, 2, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => scenarios.Inventory(2, 2, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => scenarios.HumanResources(2, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => scenarios.Blog(1, 1, -1));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => scenarios.Library(1, 1, 1, cancellation.Token));
    }
}
