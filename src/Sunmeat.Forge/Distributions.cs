namespace Sunmeat.Forge;

public sealed partial class ForgeContext
{
    /// <summary>Samples a bounded continuous uniform value.</summary>
    public double Uniform(double min, double max)
    {
        if (!double.IsFinite(min) || !double.IsFinite(max) || min > max) throw new ArgumentOutOfRangeException(nameof(max));
        var part = Unit();
        return min * (1 - part) + max * part;
    }

    /// <summary>Samples a normal variate using the Box–Muller transform.</summary>
    public double Normal(double mean = 0, double standardDeviation = 1)
    {
        if (!double.IsFinite(mean) || !double.IsFinite(standardDeviation) || standardDeviation <= 0)
            throw new ArgumentOutOfRangeException(nameof(standardDeviation));
        return Finite(mean + standardDeviation * Math.Sqrt(-2 * Math.Log(1 - Unit())) * Math.Cos(2 * Math.PI * Unit()));
    }

    /// <summary>Samples the exponential of a normal variate.</summary>
    public double LogNormal(double mean = 0, double standardDeviation = 1) => Finite(Math.Exp(Normal(mean, standardDeviation)));

    /// <summary>Samples a nonnegative exponential variate from a positive rate.</summary>
    public double Exponential(double rate)
    {
        if (!double.IsFinite(rate) || rate <= 0) throw new ArgumentOutOfRangeException(nameof(rate));
        return Finite(-Math.Log(1 - Unit()) / rate);
    }

    /// <summary>Samples a binomial variate using up to 10,000 trials.</summary>
    public int Binomial(int trials, double probability)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(trials);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trials, 10_000);
        if (!(probability >= 0 && probability <= 1)) throw new ArgumentOutOfRangeException(nameof(probability));
        var hits = 0;
        for (var i = 0; i < trials; i++) if (Bool(probability)) hits++;
        return hits;
    }

    /// <summary>Samples a Poisson variate for a mean between zero and 64.</summary>
    public int Poisson(double mean)
    {
        if (!double.IsFinite(mean) || mean < 0 || mean > 64) throw new ArgumentOutOfRangeException(nameof(mean));
        var limit = Math.Exp(-mean);
        var product = 1d;
        var count = 0;
        do { product *= Unit(); count++; } while (product > limit);
        return count - 1;
    }

    /// <summary>Samples a triangular variate with the given minimum, mode and maximum.</summary>
    public double Triangular(double min, double mode, double max)
    {
        var width = max - min;
        if (!double.IsFinite(width) || width <= 0 || !(mode >= min && mode <= max)) throw new ArgumentOutOfRangeException(nameof(mode));
        var cut = (mode - min) / width;
        var sample = Unit();
        return sample < cut ? min + width * Math.Sqrt(sample * cut) : max - width * Math.Sqrt((1 - sample) * (1 - cut));
    }

    /// <summary>Picks a value in proportion to its finite nonnegative weight.</summary>
    public T WeightedPick<T>(params (T Value, double Weight)[] choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        double total = 0;
        var last = -1;
        for (var i = 0; i < choices.Length; i++)
        {
            var weight = choices[i].Weight;
            if (!double.IsFinite(weight) || weight < 0) throw new ArgumentOutOfRangeException(nameof(choices));
            if (weight > 0) last = i;
            total += weight;
        }
        if (!(total > 0) || !double.IsFinite(total)) throw new ArgumentOutOfRangeException(nameof(choices));
        var value = Unit() * total;
        foreach (var choice in choices)
        {
            if (value < choice.Weight) return choice.Value;
            value -= choice.Weight;
        }
        return choices[last].Value;
    }

    private static double Finite(double value) => double.IsFinite(value) ? value :
        throw new ForgeException("FORGE_DISTRIBUTION", "$", "The sampled value is outside the finite double range.");
}
