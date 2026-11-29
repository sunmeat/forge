# Statistical distributions

[Українська](uk/distributions.md) · [README](../README.md)

`Uniform(min, max)` samples a continuous uniform value. `Bool(p)` is a Bernoulli draw. `Normal` uses Box–Muller and `LogNormal` exponentiates the result. `Exponential` takes a strictly positive rate. `Binomial` uses up to 10,000 Bernoulli trials. `Poisson` uses product sampling with mean in [0, 64]. `Triangular` requires `min < max` and an in-range mode. `WeightedPick` requires finite nonnegative weights with a positive finite sum. Overflowing floating-point results produce a diagnostic. To restrict a distribution to an interval, use an explicit retry budget in a row constraint. Rejecting outside the interval changes the distribution and can exhaust the budget.

For trend, periodic seasonality, Gaussian noise, injected anomalies and missing observations, see [synthetic time series](time-series.md).
