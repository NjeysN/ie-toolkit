using System.Text.Json;
using IEToolkit.Core.Forecasting;
using IEToolkit.Core.Inventory;
using IEToolkit.Core.Statistics;

namespace IEToolkit.Tests.Reference;

/// <summary>
/// Differential tests: the library must agree with values computed independently by numpy, scipy and
/// statsmodels (see tools/reference/generate.py). EOQ and EPQ there come from numerical minimization,
/// not the formula.
/// </summary>
public class ReferenceValueTests
{
    private static readonly JsonElement Ref = Load();

    private static JsonElement Load()
    {
        // Next to the test assembly, or found by walking up from it (for other test runners).
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            foreach (var candidate in new[] { Path.Combine(dir.FullName, "Reference", "reference-values.json"),
                                              Path.Combine(dir.FullName, "tests", "IEToolkit.Tests", "Reference", "reference-values.json") })
                if (File.Exists(candidate))
                    return JsonDocument.Parse(File.ReadAllText(candidate)).RootElement;
            dir = dir.Parent;
        }
        throw new FileNotFoundException("reference-values.json not found");
    }

    private static double D(JsonElement e, string name) => e.GetProperty(name).GetDouble();
    private static double[] Arr(JsonElement e, string name) => e.GetProperty(name).EnumerateArray().Select(x => x.GetDouble()).ToArray();

    [Fact]
    public void Inverse_normal_matches_scipy()
    {
        foreach (var c in Ref.GetProperty("inverseNormal").EnumerateArray())
            Assert.Equal(D(c, "z"), Normal.InverseCdf(D(c, "p")), 1e-8);
    }

    [Fact]
    public void Reorder_point_and_newsvendor_match_scipy()
    {
        foreach (var c in Ref.GetProperty("reorderPoint").EnumerateArray())
            Assert.Equal(D(c, "reorderPoint"),
                InventoryModels.ReorderPoint(D(c, "dailyDemand"), D(c, "leadTime"), D(c, "stdDev"), D(c, "serviceLevel")).ReorderPoint, 1e-6);

        foreach (var c in Ref.GetProperty("newsvendor").EnumerateArray())
            Assert.Equal(D(c, "quantity"),
                InventoryModels.Newsvendor(D(c, "mean"), D(c, "stdDev"), D(c, "underage"), D(c, "overage")).Quantity, 1e-6);
    }

    [Fact]
    public void Eoq_and_epq_match_numerical_minimization()
    {
        foreach (var c in Ref.GetProperty("eoq").EnumerateArray())
        {
            var r = InventoryModels.Eoq(D(c, "demand"), D(c, "orderCost"), D(c, "holdingCost"));
            Assert.Equal(D(c, "quantity"), r.Quantity, 1e-3 * r.Quantity);   // the optimizer stops near, not at, Q*
            Assert.Equal(D(c, "cost"), r.TotalCost, 1e-9 * r.TotalCost);     // the cost curve is flat at Q*
            Assert.True(r.TotalCost <= D(c, "cost") + 1e-9);                  // the formula is never beaten
        }
        foreach (var c in Ref.GetProperty("epq").EnumerateArray())
        {
            var r = InventoryModels.Epq(D(c, "demand"), D(c, "setupCost"), D(c, "holdingCost"), D(c, "productionRate"));
            Assert.Equal(D(c, "quantity"), r.Quantity, 1e-3 * r.Quantity);
            Assert.Equal(D(c, "cost"), r.TotalCost, 1e-9 * r.TotalCost);
        }
    }

    [Fact]
    public void Exponential_smoothing_matches_statsmodels()
    {
        foreach (var c in Ref.GetProperty("exponentialSmoothing").EnumerateArray())
        {
            var r = Forecaster.Forecast(Arr(c, "data"), ForecastMethod.ExponentialSmoothing, new() { Alpha = D(c, "alpha") });
            AssertForecasts(Arr(c, "forecasts"), r, firstPeriod: 2);
            Assert.Equal(D(c, "next"), r.NextForecast, 1e-9);
        }
    }

    [Fact]
    public void Holt_matches_statsmodels()
    {
        foreach (var c in Ref.GetProperty("holt").EnumerateArray())
        {
            var r = Forecaster.Forecast(Arr(c, "data"), ForecastMethod.Holt, new() { Alpha = D(c, "alpha"), Beta = D(c, "beta") });
            AssertForecasts(Arr(c, "forecasts"), r, firstPeriod: 2);
            Assert.Equal(D(c, "next"), r.NextForecast, 1e-9);
        }
    }

    [Fact]
    public void Linear_trend_matches_numpy_polyfit()
    {
        foreach (var c in Ref.GetProperty("linearTrend").EnumerateArray())
        {
            var r = Forecaster.Forecast(Arr(c, "data"), ForecastMethod.LinearTrend);
            AssertForecasts(Arr(c, "forecasts"), r, firstPeriod: 3);
            Assert.Equal(D(c, "next"), r.NextForecast, 1e-9);
        }
    }

    [Fact]
    public void Moving_average_and_error_measures_match_numpy()
    {
        foreach (var c in Ref.GetProperty("movingAverage").EnumerateArray())
        {
            int n = c.GetProperty("periods").GetInt32();
            var r = Forecaster.Forecast(Arr(c, "data"), ForecastMethod.MovingAverage, new() { Periods = n });
            AssertForecasts(Arr(c, "forecasts"), r, firstPeriod: n + 1);
            Assert.Equal(D(c, "next"), r.NextForecast, 1e-9);
            Assert.Equal(D(c, "mad"), r.Mad, 1e-9);
            Assert.Equal(D(c, "mse"), r.Mse, 1e-9);
            Assert.Equal(D(c, "mape"), r.Mape, 1e-9);
        }
    }

    private static void AssertForecasts(double[] expected, ForecastResult r, int firstPeriod)
    {
        Assert.True(r.Points.Count(p => p.Actual is not null && p.Forecast is not null) == expected.Length,
            $"expected {expected.Length} forecasts");
        for (int i = 0; i < expected.Length; i++)
            Assert.Equal(expected[i], r.Points[firstPeriod - 1 + i].Forecast!.Value, 1e-9);
    }
}
