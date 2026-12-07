namespace IEToolkit.Core.Forecasting;

public enum ForecastMethod
{
    /// <summary>Average of the last n periods.</summary>
    MovingAverage,
    /// <summary>Weighted average of the last n periods.</summary>
    WeightedMovingAverage,
    /// <summary>Simple exponential smoothing with α.</summary>
    ExponentialSmoothing,
    /// <summary>Holt's method: exponential smoothing with a trend (α, β).</summary>
    Holt,
    /// <summary>Least-squares straight line through the periods before the one being forecast.</summary>
    LinearTrend
}

/// <summary>Settings for a forecast. Only the ones the chosen method uses matter.</summary>
public sealed record ForecastOptions
{
    public int Periods { get; init; } = 3;
    /// <summary>Weights for WMA, oldest period first. Their count sets n.</summary>
    public IReadOnlyList<double> Weights { get; init; } = [1, 2, 3];
    public double Alpha { get; init; } = 0.3;
    public double Beta { get; init; } = 0.3;
}

/// <summary>One period: the actual value (if known) and the forecast made for it (if any).</summary>
public sealed record ForecastPoint(int Period, double? Actual, double? Forecast)
{
    public double? Error => Actual is { } a && Forecast is { } f ? a - f : null;
}

/// <summary>Forecasts for every period plus the next one, with accuracy measures.</summary>
public sealed class ForecastResult
{
    /// <param name="scoreFromPeriod">Only periods from this one on count toward the accuracy measures.</param>
    public ForecastResult(ForecastMethod method, IReadOnlyList<ForecastPoint> points, int scoreFromPeriod = 1)
    {
        Method = method;
        Points = points;
        ScoredFrom = scoreFromPeriod;
        var errors = points.Where(p => p.Error is not null && p.Period >= scoreFromPeriod).ToList();
        ErrorCount = errors.Count;
        if (ErrorCount == 0) return;

        var e = errors.Select(p => p.Error!.Value).ToList();
        Bias = e.Average();
        Mad = e.Average(Math.Abs);
        Mse = e.Average(x => x * x);
        var pct = errors.Where(p => p.Actual != 0).Select(p => Math.Abs(p.Error!.Value / p.Actual!.Value)).ToList();
        Mape = pct.Count == 0 ? double.NaN : pct.Average() * 100;
        TrackingSignal = Mad == 0 ? 0 : e.Sum() / Mad;
    }

    public ForecastMethod Method { get; }
    public IReadOnlyList<ForecastPoint> Points { get; }

    /// <summary>Forecast for the first period after the data.</summary>
    public double NextForecast => Points[^1].Forecast ?? double.NaN;

    /// <summary>First period counted in the accuracy measures.</summary>
    public int ScoredFrom { get; }

    /// <summary>First period that has both an actual value and a forecast, or null if none does.</summary>
    public int? FirstForecastPeriod => Points.FirstOrDefault(p => p.Error is not null)?.Period;

    public int ErrorCount { get; }
    /// <summary>Mean error (actual − forecast). Positive means the method under-forecasts.</summary>
    public double Bias { get; }
    public double Mad { get; }
    public double Mse { get; }
    /// <summary>Mean absolute percentage error, in percent. Periods with zero demand are skipped.</summary>
    public double Mape { get; }
    /// <summary>Running sum of errors ÷ MAD. Outside about ±4 suggests the forecast is biased.</summary>
    public double TrackingSignal { get; }
}

/// <summary>Time series forecasting methods. Periods are numbered from 1.</summary>
public static class Forecaster
{
    public static ForecastResult Forecast(IReadOnlyList<double> actuals, ForecastMethod method, ForecastOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(actuals);
        options ??= new ForecastOptions();
        if (actuals.Count < 2) throw new ArgumentException("Enter at least 2 periods of data.");

        // f[t] is the forecast for period t+1 (0-based index t); index n is the next period.
        int n = actuals.Count;
        var f = new double?[n + 1];

        switch (method)
        {
            case ForecastMethod.MovingAverage:
            {
                int k = options.Periods;
                if (k < 1 || k >= n + 1) throw new ArgumentException($"Moving average needs 1 to {n} periods.");
                for (int t = k; t <= n; t++)
                    f[t] = actuals.Skip(t - k).Take(k).Average();
                break;
            }
            case ForecastMethod.WeightedMovingAverage:
            {
                var w = options.Weights;
                int k = w.Count;
                if (k < 1 || k > n) throw new ArgumentException($"Use 1 to {n} weights.");
                if (w.Any(x => x < 0) || w.Sum() <= 0) throw new ArgumentException("Weights must be non-negative and not all zero.");
                for (int t = k; t <= n; t++)
                    f[t] = Enumerable.Range(0, k).Sum(i => w[i] * actuals[t - k + i]) / w.Sum();
                break;
            }
            case ForecastMethod.ExponentialSmoothing:
            {
                double a = Smoothing(options.Alpha, "α");
                f[1] = actuals[0]; // the first forecast is the first actual value
                for (int t = 2; t <= n; t++)
                    f[t] = f[t - 1] + a * (actuals[t - 1] - f[t - 1]);
                break;
            }
            case ForecastMethod.Holt:
            {
                double a = Smoothing(options.Alpha, "α"), b = Smoothing(options.Beta, "β");
                double level = actuals[0], trend = actuals[1] - actuals[0];
                for (int t = 1; t < n; t++)
                {
                    f[t] = level + trend;
                    double prev = level;
                    level = a * actuals[t] + (1 - a) * (level + trend);
                    trend = b * (level - prev) + (1 - b) * trend;
                }
                f[n] = level + trend;
                break;
            }
            case ForecastMethod.LinearTrend:
            {
                // Each forecast only uses earlier periods, like the other methods. Fitting the line to all
                // the data and then scoring it on the same data would make its errors look smaller than they are.
                for (int t = 2; t <= n; t++)
                {
                    var (intercept, slope) = LinearFit(actuals.Take(t).ToList());
                    f[t] = intercept + slope * (t + 1);
                }
                break;
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(method));
        }

        var points = Enumerable.Range(0, n + 1)
            .Select(t => new ForecastPoint(t + 1, t < n ? actuals[t] : null, f[t]))
            .ToList();
        return new ForecastResult(method, points);
    }

    /// <summary>
    /// Runs every method on the same data and scores them all on the same periods: from the first period
    /// where every method has a forecast. Methods whose settings don't fit the data are left out.
    /// All forecasts are one step ahead and use only earlier periods, so the comparison is out-of-sample.
    /// </summary>
    public static IReadOnlyList<ForecastResult> Compare(IReadOnlyList<double> actuals, ForecastOptions? options = null)
    {
        var results = new List<ForecastResult>();
        foreach (var m in Enum.GetValues<ForecastMethod>())
        {
            try { results.Add(Forecast(actuals, m, options)); }
            catch (ArgumentException) { /* e.g. a moving average window longer than the data */ }
        }
        // A method with no forecast for any known period can't be scored, so it can't be compared.
        results = results.Where(r => r.FirstForecastPeriod is not null).ToList();
        if (results.Count == 0) return results;

        int from = results.Max(r => r.FirstForecastPeriod!.Value);
        return results.Select(r => new ForecastResult(r.Method, r.Points, from)).ToList();
    }

    /// <summary>Least-squares line y = a + b·t with t = 1, 2, ..., n.</summary>
    public static (double Intercept, double Slope) LinearFit(IReadOnlyList<double> y)
    {
        int n = y.Count;
        double tMean = (n + 1) / 2.0, yMean = y.Average();
        double sxy = 0, sxx = 0;
        for (int i = 0; i < n; i++)
        {
            double dt = i + 1 - tMean;
            sxy += dt * (y[i] - yMean);
            sxx += dt * dt;
        }
        // sxx > 0 because every caller passes at least 2 periods.
        double slope = sxy / sxx;
        return (yMean - slope * tMean, slope);
    }

    private static double Smoothing(double v, string name) =>
        v > 0 && v <= 1 ? v : throw new ArgumentException($"{name} must be between 0 and 1.");
}
