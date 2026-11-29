namespace Sunmeat.Forge;

public static partial class ForgeRules
{
    /// <summary>Generates signed 64-bit integers within inclusive bounds.</summary>
    public static ForgeMemberRule<T, long> Between<T>(this ForgeMemberRule<T, long> rule, long min, long max) => rule.Use(row => row.Long(min, max));

    /// <summary>Generates finite floating-point values within ordered bounds.</summary>
    public static ForgeMemberRule<T, double> Between<T>(this ForgeMemberRule<T, double> rule, double min, double max) => rule.Use(row => row.Uniform(min, max));

    /// <summary>Generates finite single-precision values within ordered bounds.</summary>
    public static ForgeMemberRule<T, float> Between<T>(this ForgeMemberRule<T, float> rule, float min, float max) => rule.Use(row => (float)row.Uniform(min, max));

    /// <summary>Assigns incrementing 64-bit keys starting at the supplied value.</summary>
    public static ForgeMemberRule<T, long> Sequential<T>(this ForgeMemberRule<T, long> rule, long start = 1) => rule.Use(row => checked(start + row.Index));

    /// <summary>Samples a normal distribution.</summary>
    public static ForgeMemberRule<T, double> Normal<T>(this ForgeMemberRule<T, double> rule, double mean = 0, double standardDeviation = 1) =>
        rule.Use(row => row.Normal(mean, standardDeviation));

    /// <summary>Samples a log-normal distribution.</summary>
    public static ForgeMemberRule<T, double> LogNormal<T>(this ForgeMemberRule<T, double> rule, double mean = 0, double standardDeviation = 1) =>
        rule.Use(row => row.LogNormal(mean, standardDeviation));

    /// <summary>Samples an exponential distribution.</summary>
    public static ForgeMemberRule<T, double> Exponential<T>(this ForgeMemberRule<T, double> rule, double rate) => rule.Use(row => row.Exponential(rate));

    /// <summary>Samples a triangular distribution.</summary>
    public static ForgeMemberRule<T, double> Triangular<T>(this ForgeMemberRule<T, double> rule, double min, double mode, double max) =>
        rule.Use(row => row.Triangular(min, mode, max));

    /// <summary>Samples a binomial distribution.</summary>
    public static ForgeMemberRule<T, int> Binomial<T>(this ForgeMemberRule<T, int> rule, int trials, double probability) => rule.Use(row => row.Binomial(trials, probability));

    /// <summary>Samples a Poisson distribution.</summary>
    public static ForgeMemberRule<T, int> Poisson<T>(this ForgeMemberRule<T, int> rule, double mean) => rule.Use(row => row.Poisson(mean));
}
