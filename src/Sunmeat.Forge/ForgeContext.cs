using System.Globalization;
using System.Text;

namespace Sunmeat.Forge;

/// <summary>A row-local random stream and the values available to a custom generation rule.</summary>
public sealed partial class ForgeContext
{
    internal static readonly IReadOnlyDictionary<string, object?> EmptyFields = new Dictionary<string, object?>();
    private readonly LocaleData locale;
    private readonly IReadOnlyDictionary<string, object?> fields;
    private ulong state;
    private ForgePerson? person;
    private ForgeAddress? address;

    internal ForgeContext(ulong seed, long index, ForgeOptions options, LocaleData locale, IReadOnlyDictionary<string, object?>? fields = null)
    {
        (state, Index, Options, this.locale) = (seed, index, options, locale);
        this.fields = fields ?? EmptyFields;
    }

    /// <summary>The zero-based row index within this operation.</summary>
    public long Index { get; }
    /// <summary>The generation policy.</summary>
    public ForgeOptions Options { get; }
    /// <summary>Reads a generated member after its declared dependency has been evaluated.</summary>
    public T Get<T>(string name) => fields.TryGetValue(name, out var value) ? (T)value! :
        throw new ForgeException("FORGE_DEPENDENCY", name, "The requested dependency has no generated value.");

    internal ForgeContext Child(IReadOnlyDictionary<string, object?> values) => new(Next(), Index, Options, locale, values);
    internal static ulong Mix(ulong value)
    {
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
        return value ^ (value >> 31);
    }
    internal ulong Next() => Mix(state += 0x9E3779B97F4A7C15UL);
    private ulong Below(ulong range)
    {
        if (range == 0) return Next();
        var threshold = unchecked(0UL - range) % range;
        ulong sample;
        do { sample = Next(); } while (sample < threshold);
        return sample % range;
    }

    /// <summary>Samples a signed 64-bit integer within inclusive bounds, including the full range.</summary>
    public long Long(long min, long max)
    {
        if (min > max) throw new ArgumentOutOfRangeException(nameof(max));
        return unchecked((long)((ulong)min + Below((ulong)max - (ulong)min + 1)));
    }
    /// <summary>Samples an integer within inclusive bounds.</summary>
    public int Int(int min = 0, int max = 1000) => (int)Long(min, max);
    /// <summary>Samples a decimal between finite, ordered decimal bounds.</summary>
    public decimal Decimal(decimal min = 0, decimal max = 1000)
    {
        if (min > max) throw new ArgumentOutOfRangeException(nameof(max));
        var part = (decimal)Unit();
        return min >= 0 || max <= 0 ? min + (max - min) * part : min * (1 - part) + max * part;
    }
    /// <summary>Samples uniformly from [0, 1).</summary>
    public double Unit() => (Next() >> 11) * (1d / (1UL << 53));
    /// <summary>Samples a Boolean with the given probability of true.</summary>
    public bool Bool(double probability = .5)
    {
        if (!(probability >= 0 && probability <= 1)) throw new ArgumentOutOfRangeException(nameof(probability));
        return Unit() < probability;
    }
    /// <summary>Picks one element from a nonempty list.</summary>
    public T Pick<T>(IReadOnlyList<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0) throw new ArgumentException("The list must contain an item.", nameof(items));
        return items[Int(0, items.Count - 1)];
    }
    /// <summary>Produces a version 4 fixture GUID from the current stream.</summary>
    public Guid Guid()
    {
        Span<byte> bytes = stackalloc byte[16];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt64BigEndian(bytes, Next());
        System.Buffers.Binary.BinaryPrimitives.WriteUInt64BigEndian(bytes[8..], Next());
        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x40);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        return new Guid(bytes, bigEndian: true);
    }
    /// <summary>Samples a date within inclusive bounds.</summary>
    public DateOnly Date(DateOnly min, DateOnly max) => DateOnly.FromDayNumber(Int(min.DayNumber, max.DayNumber));
    /// <summary>Formats a date using the selected locale's culture.</summary>
    public string FormatDate(DateOnly value, string format = "d") => locale.FormatDate(value, format);
    /// <summary>Returns a localized given name.</summary>
    public string FirstName() => Pick(locale.Given);
    /// <summary>Returns a localized family name.</summary>
    public string LastName() => Pick(locale.Family);
    /// <summary>Formats the profile name with local ordering.</summary>
    public string FullName() => Person().FullName;
    /// <summary>Returns a consistent row-local synthetic person.</summary>
    public ForgePerson Person()
    {
        if (person is not null) return person;
        var given = FirstName();
        var family = LastName();
        var full = locale.FamilyFirst ? family + locale.NameSeparator + given : given + locale.NameSeparator + family;
        var date = Date(Options.ReferenceDate.AddYears(-75), Options.ReferenceDate.AddYears(-18));
        var age = Options.ReferenceDate.Year - date.Year;
        if (date.AddYears(age) > Options.ReferenceDate) age--;
        return person = new(given, family, full, date, age, Username(given, family), Phone(), Place());
    }
    /// <summary>Returns the stable email for this profile in the reserved example domain.</summary>
    public string Email() => Person().Email;
    /// <summary>Returns a reserved demo phone number or a locale-shaped masked number.</summary>
    public string Phone() => locale.Tag switch
    {
        "en-US" => I($"+1 202 555 {Int(100, 199):0000}"),
        "en-GB" => I($"+44 7700 900{Int(0, 999):000}"),
        _ => locale.PhoneMask
    };
    /// <summary>Returns a consistent city, region, postal code and fictional street for this profile.</summary>
    public ForgeAddress Place()
    {
        if (address is not null) return address;
        var city = Pick(locale.Places);
        var number = I($"{Int(1, 150)}");
        var street = Pick(locale.Streets);
        var line = string.Format(CultureInfo.InvariantCulture, locale.AddressLayout, [number, street, city.Region, city.City]);
        return address = new(line, city.City, city.Region, city.PostalCode, locale.Country);
    }
    /// <summary>Generates a fictional company name with a local suffix.</summary>
    public string CompanyName() => $"{Pick(locale.CompanyWords)} {Pick(locale.CompanyWords)} {CompanySuffix()}";
    /// <summary>Returns the local company suffix used by this catalog.</summary>
    public string CompanySuffix() => locale.CompanySuffix;
    /// <summary>Samples a localized business department.</summary>
    public string Department() => Pick(locale.Departments);
    /// <summary>Samples a localized industry label.</summary>
    public string Industry() => Pick(locale.Industries);
    /// <summary>Returns a localized fixture product name.</summary>
    public string ProductName() => Pick(locale.Products);
    /// <summary>Returns a localized fixture job title.</summary>
    public string JobTitle() => Pick(locale.Jobs);
    /// <summary>Returns a localized sentence written for the library.</summary>
    public string Sentence() => Pick(locale.Sentences);
    /// <summary>Returns the locale's ISO 4217 currency code.</summary>
    public string CurrencyCode() => locale.Currency;
    /// <summary>Returns the locale's ISO 3166-1 alpha-2 country code.</summary>
    public string CountryCode() => locale.CountryCode;
    /// <summary>Returns a reserved fixture URL.</summary>
    public Uri Url() => new($"https://example.test/{Person().Username}");
    internal static string I(FormattableString value) => value.ToString(CultureInfo.InvariantCulture);
    private string Username(string given, string family)
    {
        var name = new StringBuilder();
        foreach (var character in (given + "." + family).Normalize(NormalizationForm.FormD))
            if (char.IsAsciiLetterLower(character) || char.IsAsciiLetterUpper(character) || character == '.')
                name.Append(char.ToLowerInvariant(character));
        var stem = name.ToString().Trim('.');
        return I($"{(stem.Length == 0 ? "person" : stem)}-{Int(0, 999999):000000}");
    }
}

/// <summary>A synthetic profile with correlated age, name, email and address.</summary>
public sealed record ForgePerson(string FirstName, string LastName, string FullName, DateOnly BirthDate, int Age,
    string Username, string Phone, ForgeAddress Address)
{
    /// <summary>A non-deliverable example-domain address.</summary>
    public string Email => Username + "@example.test";
}

/// <summary>Locale-shaped fixture address with a fictional street and representative geography.</summary>
public sealed record ForgeAddress(string AddressLine, string City, string Region, string PostalCode, string Country);
