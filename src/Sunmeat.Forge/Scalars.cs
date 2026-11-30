using System.Numerics;
using System.Text;

namespace Sunmeat.Forge;

internal static class Scalars
{
    internal static bool TryGenerate(Type type, string name, string owner, ForgeContext row, out object? result)
    {
        var key = Normalize(name);
        if (type == typeof(string)) { result = Text(key, owner, row); return true; }
        if (type == typeof(ForgeAddress)) { result = row.Place(); return true; }
        if (type == typeof(ForgePerson)) { result = row.Person(); return true; }
        if (type == typeof(DateOnly) || type == typeof(DateTime) || type == typeof(DateTimeOffset))
        {
            var date = key is "birthdate" or "dateofbirth" or "dob" ? row.Person().BirthDate :
                key is "validuntil" or "enddate" or "expiresat" or "expirydate" ? row.Options.ReferenceDate.AddDays(30) :
                key is "createdat" or "validfrom" or "startdate" ? row.Options.ReferenceDate.AddDays(-30) :
                row.Date(row.Options.ReferenceDate.AddYears(-1), row.Options.ReferenceDate);
            if (type == typeof(DateOnly)) result = date;
            else if (type == typeof(DateTime)) result = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            else result = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
            return true;
        }
        if (type.IsEnum)
        {
            var values = Enum.GetValues(type);
            result = values.Length == 0 ? Activator.CreateInstance(type) : values.GetValue(row.Int(0, values.Length - 1));
            return true;
        }
        if (type == typeof(int)) result = key == "age" ? row.Person().Age : key == "id" ? checked((int)row.Index + 1) : row.Int();
        else if (type == typeof(long)) result = key == "id" ? row.Index + 1 : row.Long(0, 1_000_000);
        else if (type == typeof(uint)) result = (uint)(key == "id" ? row.Index + 1 : row.Int());
        else if (type == typeof(ulong)) result = key == "id" ? (ulong)(row.Index + 1) : row.Next();
        else if (type == typeof(short)) result = (short)row.Int(0, 1_000);
        else if (type == typeof(ushort)) result = (ushort)row.Int(0, 1_000);
        else if (type == typeof(byte)) result = (byte)row.Int(0, byte.MaxValue);
        else if (type == typeof(sbyte)) result = (sbyte)row.Int(sbyte.MinValue, sbyte.MaxValue);
        else if (type == typeof(Int128)) result = (Int128)row.Long(long.MinValue, long.MaxValue);
        else if (type == typeof(UInt128)) result = (UInt128)row.Next();
        else if (type == typeof(BigInteger)) result = new BigInteger(row.Next());
        else if (type == typeof(nint)) result = (nint)row.Int();
        else if (type == typeof(nuint)) result = (nuint)row.Int();
        else if (type == typeof(bool)) result = row.Bool();
        else if (type == typeof(decimal)) result = key is "price" or "amount" or "cost" ? decimal.Round(row.Decimal(1, 1000), 2) : row.Decimal();
        else if (type == typeof(double)) result = row.Uniform(0, 1000);
        else if (type == typeof(float)) result = (float)row.Uniform(0, 1000);
        else if (type == typeof(Half)) result = (Half)row.Uniform(0, 1000);
        else if (type == typeof(Guid)) result = row.Guid();
        else if (type == typeof(Uri)) result = row.Url();
        else if (type == typeof(TimeOnly)) result = new TimeOnly(row.Int(0, 23), row.Int(0, 59));
        else if (type == typeof(TimeSpan)) result = TimeSpan.FromMinutes(row.Int(0, 1440));
        else if (type == typeof(char)) result = (char)row.Int('A', 'Z');
        else if (type == typeof(Rune)) result = new Rune(row.Int('A', 'Z'));
        else if (type == typeof(object)) result = row.Sentence();
        else { result = null; return false; }
        return true;
    }

    private static string Text(string name, string owner, ForgeContext row) => name switch
    {
        "firstname" or "givenname" or "імя" => row.Person().FirstName,
        "lastname" or "familyname" or "surname" or "прізвище" => row.Person().LastName,
        "fullname" or "displayname" or "contactname" => row.FullName(),
        "email" or "emailaddress" or "contactemail" => row.Email(),
        "username" or "login" => row.Person().Username,
        "phone" or "phonenumber" or "mobile" => row.Person().Phone,
        "city" or "town" => row.Place().City,
        "region" or "state" or "province" => row.Place().Region,
        "country" => row.Place().Country,
        "countrycode" => row.CountryCode(),
        "zip" or "zipcode" or "postcode" or "postalcode" => row.Place().PostalCode,
        "street" or "address" or "addressline" or "addressline1" => row.Place().AddressLine,
        "company" or "companyname" or "businessname" or "employer" or "employername" => row.CompanyName(),
        "companysuffix" => row.CompanySuffix(),
        "department" or "departmentname" => row.Department(),
        "industry" or "businesssector" => row.Industry(),
        "productname" => row.ProductName(),
        "currency" or "currencycode" => row.CurrencyCode(),
        "jobtitle" or "occupation" or "positiontitle" => row.JobTitle(),
        "url" or "website" or "homepage" => row.Url().AbsoluteUri,
        "description" or "bio" or "text" or "message" => row.Sentence(),
        "sku" => ForgeContext.I($"SYN-{row.Int(1000, 9999)}-{row.Index + 1}"),
        "password" or "secret" or "token" or "apikey" => "fixture-only",
        "id" => ForgeContext.I($"fixture-{row.Index + 1}"),
        "name" when owner.Contains("Product", StringComparison.OrdinalIgnoreCase) => row.ProductName(),
        "name" when owner.Contains("Company", StringComparison.OrdinalIgnoreCase) => row.CompanyName(),
        "name" => row.FullName(),
        _ => ForgeContext.I($"sample-{row.Int(100_000, 999_999)}")
    };

    internal static string Normalize(string name)
    {
        if (name.Length == 0) return "";
        Span<char> storage = name.Length < 256 ? stackalloc char[name.Length] : new char[name.Length];
        var count = 0;
        foreach (var character in name)
            if (char.IsLetterOrDigit(character)) storage[count++] = char.ToLowerInvariant(character);
        return new string(storage[..count]);
    }
}
