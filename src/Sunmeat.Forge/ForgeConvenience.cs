namespace Sunmeat.Forge;

public static partial class Forge
{
    /// <summary>Generates a localized given name using the default or specified locale.</summary>
    public static string FirstName(string? locale = null) => (locale is null ? Shared : Create(locale)).FirstName();
    /// <summary>Generates a localized family name using the default or specified locale.</summary>
    public static string LastName(string? locale = null) => (locale is null ? Shared : Create(locale)).LastName();
    /// <summary>Generates a synthetic username using the default or specified locale.</summary>
    public static string Username(string? locale = null) => (locale is null ? Shared : Create(locale)).Username();
    /// <summary>Generates an age relative to the reference date using the default or specified locale.</summary>
    public static int Age(string? locale = null) => (locale is null ? Shared : Create(locale)).Age();
    /// <summary>Generates a birth date relative to the reference date using the default or specified locale.</summary>
    public static DateOnly BirthDate(string? locale = null) => (locale is null ? Shared : Create(locale)).BirthDate();
    /// <summary>Generates a localized country name using the default or specified locale.</summary>
    public static string Country(string? locale = null) => (locale is null ? Shared : Create(locale)).Country();
    /// <summary>Returns the ISO country code for the default or specified locale.</summary>
    public static string CountryCode(string? locale = null) => (locale is null ? Shared : Create(locale)).CountryCode();
    /// <summary>Generates a localized region using the default or specified locale.</summary>
    public static string Region(string? locale = null) => (locale is null ? Shared : Create(locale)).Region();
    /// <summary>Generates a representative postal code using the default or specified locale.</summary>
    public static string PostalCode(string? locale = null) => (locale is null ? Shared : Create(locale)).PostalCode();
    /// <summary>Generates a fictional address line using the default or specified locale.</summary>
    public static string AddressLine(string? locale = null) => (locale is null ? Shared : Create(locale)).AddressLine();
    /// <summary>Generates a localized job title using the default or specified locale.</summary>
    public static string JobTitle(string? locale = null) => (locale is null ? Shared : Create(locale)).JobTitle();
    /// <summary>Returns the company suffix for the default or specified locale.</summary>
    public static string CompanySuffix(string? locale = null) => (locale is null ? Shared : Create(locale)).CompanySuffix();
    /// <summary>Generates a business department using the default or specified locale.</summary>
    public static string Department(string? locale = null) => (locale is null ? Shared : Create(locale)).Department();
    /// <summary>Generates an industry label using the default or specified locale.</summary>
    public static string Industry(string? locale = null) => (locale is null ? Shared : Create(locale)).Industry();
    /// <summary>Generates a localized fixture sentence using the default or specified locale.</summary>
    public static string Sentence(string? locale = null) => (locale is null ? Shared : Create(locale)).Sentence();
    /// <summary>Generates the locale's currency code using the default or specified locale.</summary>
    public static string CurrencyCode(string? locale = null) => (locale is null ? Shared : Create(locale)).CurrencyCode();
    /// <summary>Generates a URL in the reserved example domain using the default or specified locale.</summary>
    public static Uri Url(string? locale = null) => (locale is null ? Shared : Create(locale)).Url();
    /// <summary>Generates a synthetic price rounded to two decimal places using the default or specified locale.</summary>
    public static decimal Price(string? locale = null) => (locale is null ? Shared : Create(locale)).Price();
    /// <summary>Generates a synthetic stock-keeping identifier using the default or specified locale.</summary>
    public static string Sku(string? locale = null) => (locale is null ? Shared : Create(locale)).Sku();
    /// <summary>Generates a localized fixture using the specified locale.</summary>
    public static string FullName(string locale) => Create(locale).FullName();
    /// <summary>Generates a localized fixture using the specified locale.</summary>
    public static string Email(string locale) => Create(locale).Email();
    /// <summary>Generates a localized fixture using the specified locale.</summary>
    public static string Phone(string locale) => Create(locale).Phone();
    /// <summary>Generates a localized fixture using the specified locale.</summary>
    public static string City(string locale) => Create(locale).City();
    /// <summary>Generates a localized fixture using the specified locale.</summary>
    public static ForgeAddress Address(string locale) => Create(locale).Address();
    /// <summary>Generates a localized fixture using the specified locale.</summary>
    public static string CompanyName(string locale) => Create(locale).CompanyName();
    /// <summary>Generates a localized fixture using the specified locale.</summary>
    public static string ProductName(string locale) => Create(locale).ProductName();
    /// <summary>Generates an integer within inclusive 64-bit bounds.</summary>
    public static long Long(long min = 0, long max = 1_000_000) => Shared.Long(min, max);
    /// <summary>Generates a uniform floating-point value within finite bounds.</summary>
    public static double Double(double min = 0, double max = 1) => Shared.Double(min, max);
    /// <summary>Generates a deterministic version 4 fixture GUID.</summary>
    public static Guid Guid() => Shared.Guid();
    /// <summary>Generates a date within inclusive bounds.</summary>
    public static DateOnly DateBetween(DateOnly min, DateOnly max) => Shared.DateBetween(min, max);
    /// <summary>Formats a date using the default or specified locale's culture.</summary>
    public static string FormatDate(DateOnly value, string? locale = null, string format = "d") =>
        (locale is null ? Shared : Create(locale)).FormatDate(value, format);
    /// <summary>Generates one element from a nonempty list.</summary>
    public static T Pick<T>(IReadOnlyList<T> items) => Shared.Pick<T>(items);
    /// <summary>Generates a declared enum value.</summary>
    public static T Enum<T>() where T : struct, System.Enum => Shared.Enum<T>();
}

public sealed partial class ForgeGenerator
{
    /// <summary>Generates a localized given name.</summary>
    public string FirstName() => Sample(row => row.FirstName());
    /// <summary>Generates a localized family name.</summary>
    public string LastName() => Sample(row => row.LastName());
    /// <summary>Generates a synthetic username.</summary>
    public string Username() => Sample(row => row.Person().Username);
    /// <summary>Generates an age relative to the reference date.</summary>
    public int Age() => Sample(row => row.Person().Age);
    /// <summary>Generates a birth date relative to the reference date.</summary>
    public DateOnly BirthDate() => Sample(row => row.Person().BirthDate);
    /// <summary>Generates a localized country name.</summary>
    public string Country() => Sample(row => row.Place().Country);
    /// <summary>Returns the ISO country code of the current locale.</summary>
    public string CountryCode() => locale.CountryCode;
    /// <summary>Generates a localized region.</summary>
    public string Region() => Sample(row => row.Place().Region);
    /// <summary>Generates a representative postal code.</summary>
    public string PostalCode() => Sample(row => row.Place().PostalCode);
    /// <summary>Generates a fictional address line.</summary>
    public string AddressLine() => Sample(row => row.Place().AddressLine);
    /// <summary>Generates a localized job title.</summary>
    public string JobTitle() => Sample(row => row.JobTitle());
    /// <summary>Returns the company suffix for the current locale.</summary>
    public string CompanySuffix() => locale.CompanySuffix;
    /// <summary>Generates a localized business department.</summary>
    public string Department() => Sample(row => row.Department());
    /// <summary>Generates a localized industry label.</summary>
    public string Industry() => Sample(row => row.Industry());
    /// <summary>Generates a localized fixture sentence.</summary>
    public string Sentence() => Sample(row => row.Sentence());
    /// <summary>Generates the locale's currency code.</summary>
    public string CurrencyCode() => Sample(row => row.CurrencyCode());
    /// <summary>Generates a URL in the reserved example domain.</summary>
    public Uri Url() => Sample(row => row.Url());
    /// <summary>Generates a synthetic price rounded to two decimal places.</summary>
    public decimal Price() => Sample(row => decimal.Round(row.Decimal(1, 1000), 2));
    /// <summary>Generates a synthetic stock-keeping identifier.</summary>
    public string Sku() => Sample(row => ForgeContext.I($"SYN-{row.Int(1000, 9999)}-{row.Index + 1}"));
    /// <summary>Generates a localized city.</summary>
    public string City() => Sample(row => row.Place().City);
    /// <summary>Generates a localized company name.</summary>
    public string CompanyName() => Sample(row => row.CompanyName());
    /// <summary>Generates a localized product name.</summary>
    public string ProductName() => Sample(row => row.ProductName());
    /// <summary>Generates an integer within inclusive 64-bit bounds.</summary>
    public long Long(long min = 0, long max = 1_000_000) => Sample(row => row.Long(min, max));
    /// <summary>Generates a uniform floating-point value within finite bounds.</summary>
    public double Double(double min = 0, double max = 1) => Sample(row => row.Uniform(min, max));
    /// <summary>Generates a deterministic version 4 fixture GUID.</summary>
    public Guid Guid() => Sample(row => row.Guid());
    /// <summary>Generates a date within inclusive bounds.</summary>
    public DateOnly DateBetween(DateOnly min, DateOnly max) => Sample(row => row.Date(min, max));
    /// <summary>Formats a date using the generation locale's culture.</summary>
    public string FormatDate(DateOnly value, string format = "d") => locale.FormatDate(value, format);
    /// <summary>Generates one element from a nonempty list.</summary>
    public T Pick<T>(IReadOnlyList<T> items) => Sample(row => row.Pick(items));
    /// <summary>Generates a declared enum value.</summary>
    public T Enum<T>() where T : struct, System.Enum => Sample(row => row.Pick(System.Enum.GetValues<T>()));
    /// <summary>Generates an integer within inclusive bounds.</summary>
    public int Int(int min = 0, int max = 1000) => Sample(row => row.Int(min, max));
    /// <summary>Generates a decimal within ordered bounds.</summary>
    public decimal Decimal(decimal min = 0, decimal max = 1000) => Sample(row => row.Decimal(min, max));
    /// <summary>Samples a Boolean with the supplied probability.</summary>
    public bool Bool(double probability = .5) => Sample(row => row.Bool(probability));
}
