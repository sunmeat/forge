namespace Sunmeat.Forge;

public static partial class Forge
{
    /// <summary>Starts ready-made related fixture scenarios.</summary>
    public static ForgeScenarios Scenarios() => Shared.Scenarios();
}

public sealed partial class ForgeGenerator
{
    /// <summary>Starts ready-made related fixture scenarios using this generator's seed and locale.</summary>
    public ForgeScenarios Scenarios() => new(this);
}

/// <summary>Generates bounded, materialized domain examples with explicit keys and coherent values.</summary>
public sealed partial class ForgeScenarios
{
    private readonly ForgeGenerator generator;
    internal ForgeScenarios(ForgeGenerator generator) => this.generator = generator;

    /// <summary>Creates customers, products, orders and a fixed number of lines per order.</summary>
    public ForgeDataset ECommerce(int customers = 20, int products = 30, int orders = 100, int linesPerOrder = 2,
        CancellationToken cancellationToken = default)
    {
        generator.CheckCount(linesPerOrder);
        if (orders > 0 && linesPerOrder == 0) throw new ArgumentOutOfRangeException(nameof(linesPerOrder));
        RequireParent(orders, customers, nameof(customers));
        RequireParent(orders, products, nameof(products));
        var lineCount = Product(orders, linesPerOrder);
        var session = Begin(cancellationToken, customers, products, orders, lineCount);
        var people = session.Add(customers, row => new Customer(Id(row), row.FullName(), row.Email(), row.Place().City));
        var catalog = session.Add(products, row => new StoreProduct(Id(row), row.ProductName(), "SKU-" + Id(row).ToString(System.Globalization.CultureInfo.InvariantCulture),
            decimal.Round(row.Decimal(1, 1000), 2), row.CurrencyCode()));
        var lines = session.Add(lineCount, row =>
        {
            var product = row.Pick(catalog);
            var quantity = row.Int(1, 5);
            return new OrderLine(Id(row), (int)(row.Index / linesPerOrder) + 1, product.Id, quantity, product.Price, quantity * product.Price);
        });
        session.Add(orders, row =>
        {
            var customer = row.Pick(people);
            var date = RecentDate(row);
            decimal total = 0;
            var offset = (int)row.Index * linesPerOrder;
            for (var i = 0; i < linesPerOrder; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                total += lines[offset + i].Total;
            }
            return new StoreOrder(Id(row), customer.Id, date, total, row.CurrencyCode());
        });
        return session.Finish();
    }

    /// <summary>Creates instructors, students, courses and distinct student-course enrollments.</summary>
    public ForgeDataset University(int students = 100, int instructors = 10, int courses = 20, int enrollments = 200,
        CancellationToken cancellationToken = default)
    {
        RequireParent(courses, instructors, nameof(instructors));
        RequirePairs(enrollments, students, courses, nameof(enrollments));
        var session = Begin(cancellationToken, students, instructors, courses, enrollments);
        var learners = session.Add(students, row => new Student(Id(row), row.FullName(), row.Email()));
        var teachers = session.Add(instructors, row => new Instructor(Id(row), row.FullName(), row.Email()));
        var subjects = session.Add(courses, row => new Course(Id(row), "COURSE-" + Id(row).ToString(System.Globalization.CultureInfo.InvariantCulture),
            row.Pick(teachers).Id, row.Int(1, 6)));
        session.Add(enrollments, row =>
        {
            var student = learners[(int)(row.Index % learners.Length)];
            var course = subjects[(int)((row.Index / learners.Length + row.Index % learners.Length) % subjects.Length)];
            return new Enrollment(Id(row), student.Id, course.Id, RecentDate(row), row.Int(0, 100));
        });
        return session.Finish();
    }

    /// <summary>Creates library members, fictional books and loan history.</summary>
    public ForgeDataset Library(int members = 30, int books = 50, int loans = 100,
        CancellationToken cancellationToken = default)
    {
        RequireParent(loans, members, nameof(members));
        RequireParent(loans, books, nameof(books));
        var session = Begin(cancellationToken, members, books, loans);
        var readers = session.Add(members, row => new LibraryMember(Id(row), row.FullName(), row.Email()));
        var catalog = session.Add(books, row => new LibraryBook(Id(row), row.Sentence(), row.FullName()));
        session.Add(loans, row =>
        {
            var borrowed = RecentDate(row);
            var due = borrowed.AddDays(14);
            var latest = Math.Min(21, row.Options.ReferenceDate.DayNumber - borrowed.DayNumber);
            DateOnly? returned = latest > 0 && row.Bool(.7) ? borrowed.AddDays(row.Int(1, latest)) : null;
            return new Loan(Id(row), row.Pick(readers).Id, row.Pick(catalog).Id, borrowed, due, returned);
        });
        return session.Finish();
    }

    /// <summary>Creates departments, employees and one monthly payroll snapshot per employee.</summary>
    public ForgeDataset HumanResources(int departments = 5, int employees = 50,
        CancellationToken cancellationToken = default)
    {
        RequireParent(employees, departments, nameof(departments));
        var session = Begin(cancellationToken, departments, employees, employees);
        var units = session.Add(departments, row => new Department(Id(row), row.CompanyName()));
        var workers = session.Add(employees, row => new Employee(Id(row), row.Pick(units).Id, row.FullName(), row.Email(),
            row.JobTitle(), row.Date(row.Options.ReferenceDate.AddYears(-10), row.Options.ReferenceDate),
            decimal.Round(row.Decimal(1000, 5000), 2), row.CurrencyCode()));
        session.Add(employees, row =>
        {
            var employee = workers[(int)row.Index];
            var date = row.Options.ReferenceDate;
            return new Payroll(Id(row), employee.Id, new DateOnly(date.Year, date.Month, 1), employee.MonthlySalary, employee.CurrencyCode);
        });
        return session.Finish();
    }

    /// <summary>Creates authors, posts and comments with publication and comment dates.</summary>
    public ForgeDataset Blog(int authors = 10, int posts = 50, int comments = 200,
        CancellationToken cancellationToken = default)
    {
        RequireParent(posts, authors, nameof(authors));
        RequireParent(comments, posts, nameof(posts));
        RequireParent(comments, authors, nameof(authors));
        var session = Begin(cancellationToken, authors, posts, comments);
        var writers = session.Add(authors, row => new BlogAuthor(Id(row), row.FullName(), row.Email()));
        var articles = session.Add(posts, row => new BlogPost(Id(row), row.Pick(writers).Id, row.Sentence(), row.Sentence(), RecentDate(row)));
        session.Add(comments, row =>
        {
            var post = row.Pick(articles);
            return new BlogComment(Id(row), post.Id, row.Pick(writers).Id, row.Sentence(),
                row.Date(post.PublishedDate, row.Options.ReferenceDate));
        });
        return session.Finish();
    }

    /// <summary>Creates warehouses, items, distinct stock positions and a receipt/issue ledger per position.</summary>
    public ForgeDataset Inventory(int warehouses = 3, int products = 30, int positions = 60,
        CancellationToken cancellationToken = default)
    {
        RequirePairs(positions, warehouses, products, nameof(positions));
        var movements = Product(positions, 2);
        var session = Begin(cancellationToken, warehouses, products, positions, movements);
        var sites = session.Add(warehouses, row => new Warehouse(Id(row), row.CompanyName(), row.Place().City));
        var items = session.Add(products, row => new InventoryProduct(Id(row), row.ProductName()));
        var ledger = session.Add(movements, row =>
        {
            var position = (int)(row.Index / 2);
            var site = sites[position % sites.Length];
            var item = items[(position / sites.Length + position % sites.Length) % items.Length];
            var receipt = row.Index % 2 == 0;
            var date = row.Options.ReferenceDate.AddDays(receipt ? -2 : -1);
            return new StockMovement(Id(row), position + 1, site.Id, item.Id, date, receipt ? row.Int(50, 100) : -row.Int(1, 50));
        });
        session.Add(positions, row =>
        {
            var offset = (int)row.Index * 2;
            var receipt = ledger[offset];
            return new StockPosition(Id(row), receipt.WarehouseId, receipt.ProductId, receipt.QuantityDelta + ledger[offset + 1].QuantityDelta);
        });
        return session.Finish();
    }

    private ScenarioSession Begin(CancellationToken token, params int[] counts)
    {
        token.ThrowIfCancellationRequested();
        foreach (var count in counts) generator.CheckCount(count);
        var total = counts.Sum(count => (long)count);
        if (total > generator.Options.MaxRows) throw new ArgumentOutOfRangeException(nameof(counts), "The combined scenario exceeds MaxRows.");
        return new ScenarioSession(generator, generator.Reserve(), token);
    }

    private static int Product(int count, int multiplier)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfNegative(multiplier);
        var result = (long)count * multiplier;
        if (result > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(count));
        return (int)result;
    }

    private static void RequireParent(int children, int parents, string name)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(parents, name);
        if (children > 0 && parents == 0) throw new ArgumentOutOfRangeException(name, "A nonempty child table requires parent rows.");
    }

    private static void RequirePairs(int count, int left, int right, string name)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(left);
        ArgumentOutOfRangeException.ThrowIfNegative(right);
        if (count < 0 || count > (long)left * right) throw new ArgumentOutOfRangeException(name, "The requested distinct pairs exceed the key space.");
    }

    private static int Id(ForgeContext row) => checked((int)row.Index + 1);
    private static DateOnly RecentDate(ForgeContext row) => row.Date(row.Options.ReferenceDate.AddDays(-90), row.Options.ReferenceDate);

    private sealed class ScenarioSession(ForgeGenerator generator, ulong seed, CancellationToken token)
    {
        private readonly Dictionary<Type, object> tables = [];

        internal T[] Add<T>(int count, Func<ForgeContext, T> factory)
        {
            var rows = new T[count];
            var tableSeed = ForgeContext.Mix(seed + (ulong)tables.Count);
            for (var i = 0; i < count; i++)
            {
                token.ThrowIfCancellationRequested();
                rows[i] = factory(generator.Context(tableSeed, i));
            }
            tables.Add(typeof(T), Array.AsReadOnly(rows));
            return rows;
        }

        internal ForgeDataset Finish() => new(tables);
    }

    /// <summary>A synthetic store customer.</summary>
    public sealed record Customer(int Id, string FullName, string Email, string City);
    /// <summary>A catalog product with a fixture price and unique local SKU.</summary>
    public sealed record StoreProduct(int Id, string Name, string Sku, decimal Price, string CurrencyCode);
    /// <summary>An order with a customer key and the sum of its lines.</summary>
    public sealed record StoreOrder(int Id, int CustomerId, DateOnly OrderDate, decimal Total, string CurrencyCode);
    /// <summary>An order line with product and order keys.</summary>
    public sealed record OrderLine(int Id, int OrderId, int ProductId, int Quantity, decimal UnitPrice, decimal Total);
    /// <summary>A university student.</summary>
    public sealed record Student(int Id, string FullName, string Email);
    /// <summary>A university instructor.</summary>
    public sealed record Instructor(int Id, string FullName, string Email);
    /// <summary>A course assigned to an instructor.</summary>
    public sealed record Course(int Id, string Code, int InstructorId, int Credits);
    /// <summary>A unique student-course enrollment.</summary>
    public sealed record Enrollment(int Id, int StudentId, int CourseId, DateOnly EnrollmentDate, int Grade);
    /// <summary>A library member.</summary>
    public sealed record LibraryMember(int Id, string FullName, string Email);
    /// <summary>A fictional book with a generated title and author.</summary>
    public sealed record LibraryBook(int Id, string Title, string Author);
    /// <summary>A historical book loan, optionally returned.</summary>
    public sealed record Loan(int Id, int MemberId, int BookId, DateOnly BorrowedDate, DateOnly DueDate, DateOnly? ReturnedDate);
    /// <summary>A fictional department.</summary>
    public sealed record Department(int Id, string Name);
    /// <summary>An employee with department key and synthetic salary.</summary>
    public sealed record Employee(int Id, int DepartmentId, string FullName, string Email, string JobTitle, DateOnly HireDate, decimal MonthlySalary, string CurrencyCode);
    /// <summary>A monthly gross payroll fixture, without tax calculations.</summary>
    public sealed record Payroll(int Id, int EmployeeId, DateOnly Month, decimal GrossAmount, string CurrencyCode);
    /// <summary>A blog author or commenter.</summary>
    public sealed record BlogAuthor(int Id, string FullName, string Email);
    /// <summary>A synthetic blog post.</summary>
    public sealed record BlogPost(int Id, int AuthorId, string Title, string Body, DateOnly PublishedDate);
    /// <summary>A comment linked to a post and an author.</summary>
    public sealed record BlogComment(int Id, int PostId, int AuthorId, string Body, DateOnly CreatedDate);
    /// <summary>A warehouse with synthetic name and city.</summary>
    public sealed record Warehouse(int Id, string Name, string City);
    /// <summary>A stock catalog item.</summary>
    public sealed record InventoryProduct(int Id, string Name);
    /// <summary>A distinct warehouse-product pair with balance calculated from the ledger.</summary>
    public sealed record StockPosition(int Id, int WarehouseId, int ProductId, int QuantityOnHand);
    /// <summary>A signed stock movement linked to a stock position.</summary>
    public sealed record StockMovement(int Id, int StockPositionId, int WarehouseId, int ProductId, DateOnly MovementDate, int QuantityDelta);
}
