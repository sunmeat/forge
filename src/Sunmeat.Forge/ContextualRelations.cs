namespace Sunmeat.Forge;

/// <summary>Conservative, same-object relationships between recognized fixture members.</summary>
internal static class ContextualRelations
{
    private static readonly string[] Quantities = ["quantity", "units"];
    private static readonly string[] Prices = ["unitprice", "priceperunit", "price"];
    private static readonly string[] Companies = ["companyname", "employername", "company", "employer", "businessname"];
    private static readonly string[] Jobs = ["jobtitle", "occupation", "positiontitle"];
    private static readonly string[] Adjustments = ["tax", "taxamount", "taxrate", "discount", "discountamount", "discountrate",
        "shipping", "shippingcost", "shippingfee", "deliveryfee", "fee", "fees"];

    internal static bool MayResolve(string key, Type type) =>
        type == typeof(decimal) && key is "subtotal" or "linetotal" or "total" or "totalamount" or "unitprice" or "priceperunit" ||
        type == typeof(int) && key is "quantity" or "units" or "age" ||
        type == typeof(string) && (Companies.Contains(key, StringComparer.Ordinal) || Jobs.Contains(key, StringComparer.Ordinal)) ||
        IsDate(type) && Sources(key).Length != 0;

    internal static (bool Found, object? Value) Resolve(string key, Type type, IReadOnlyDictionary<string, Contract.Slot> slots,
        HashSet<string> ignored, Func<string, object?> read, ForgeContext context)
    {
        if (type == typeof(decimal))
        {
            if (key is "unitprice" or "priceperunit")
                return (true, decimal.Round(context.Decimal(1, 1000), 2));
            if (key is "subtotal" or "linetotal" or "total" or "totalamount")
            {
                // A generic total is ambiguous when a model has discounts, taxes or fees.
                if (key is "total" or "totalamount" && slots.Values.Any(slot => Adjustments.Contains(Scalars.Normalize(slot.Name), StringComparer.Ordinal)))
                    return (false, null);
                var quantity = Find(Quantities, typeof(int)) ?? Find(Quantities, typeof(long));
                var price = Find(Prices, typeof(decimal));
                if (quantity is not null && price is not null && read(quantity) is { } units && read(price) is decimal amount)
                {
                    try { return (true, Convert.ToDecimal(units, System.Globalization.CultureInfo.InvariantCulture) * amount); }
                    catch (OverflowException)
                    {
                        throw ObjectSession.Error("FORGE_CONTEXT_VALUE", "$." + key, "The calculated amount exceeds the decimal range.");
                    }
                }
            }
        }
        if (type == typeof(int))
        {
            if (key is "quantity" or "units" && Find(Prices, typeof(decimal)) is not null)
                return (true, context.Int(1, 20));
            if (key == "age" && Find(["birthdate", "dateofbirth", "dob"], typeof(DateOnly)) is { } birth && read(birth) is DateOnly date)
            {
                var reference = context.Options.ReferenceDate;
                var age = reference.Year - date.Year;
                if (date.AddYears(age) > reference) age--;
                return (true, age);
            }
        }
        if (type == typeof(string))
        {
            var aliases = Companies.Contains(key, StringComparer.Ordinal) ? Companies : Jobs;
            var canonical = Find(aliases, typeof(string));
            if (canonical is not null && Scalars.Normalize(canonical) != key && read(canonical) is string text)
                return (true, text);
        }
        if (IsDate(type))
        {
            var source = Find(Sources(key), type);
            if (source is not null && read(source) is { } start)
            {
                var days = context.Int(1, 14);
                try
                {
                    return start switch
                    {
                        DateOnly date => (true, date.AddDays(days)),
                        DateTime date => (true, date.AddDays(days)),
                        DateTimeOffset date => (true, date.AddDays(days)),
                        _ => (false, null)
                    };
                }
                catch (ArgumentOutOfRangeException) { return (true, start); }
            }
        }
        return (false, null);

        string? Find(string[] aliases, Type expected)
        {
            foreach (var alias in aliases)
            {
                string? candidate = null;
                foreach (var slot in slots.Values)
                {
                    if (ignored.Contains(slot.Name) || (Nullable.GetUnderlyingType(slot.Type) ?? slot.Type) != expected ||
                        Scalars.Normalize(slot.Name) != alias) continue;
                    if (candidate is not null) return null; // Ambiguous normalized names are not guessed.
                    candidate = slot.Name;
                }
                if (candidate is not null) return candidate;
            }
            return null;
        }
    }

    private static bool IsDate(Type type) => type == typeof(DateOnly) || type == typeof(DateTime) || type == typeof(DateTimeOffset);

    private static string[] Sources(string key) => key switch
    {
        "shippedat" or "shipdate" or "shippingdate" or "shipmentdate" => ["orderdate", "orderedat", "createdat"],
        "deliveredat" or "deliverydate" => ["shippedat", "shipdate", "shippingdate", "shipmentdate", "orderdate", "orderedat", "createdat"],
        "updatedat" or "modifiedat" => ["createdat"],
        "enddate" or "endsat" => ["startdate", "startsat"],
        "validuntil" or "expiresat" or "expirydate" => ["validfrom", "startdate", "createdat"],
        "terminationdate" or "employmentenddate" => ["hiredate", "employmentstartdate"],
        _ => []
    };
}
