using IEToolkit.Core.Forecasting;

namespace IEToolkit.Tests.Forecasting;

public class ForecasterTests
{
    private static readonly double[] Linear = [10, 12, 14, 16];

    [Fact]
    public void Moving_average_uses_the_last_n_periods()
    {
        var r = Forecaster.Forecast(Linear, ForecastMethod.MovingAverage, new() { Periods = 3 });

        Assert.Equal(12, r.Points[3].Forecast!.Value);   // period 4: (10 + 12 + 14) / 3
        Assert.Equal(14, r.NextForecast);
        Assert.Equal(1, r.ErrorCount);
        Assert.Equal(4, r.Mad);
    }

    [Fact]
    public void Weighted_moving_average_applies_weights_oldest_first()
    {
        var r = Forecaster.Forecast(Linear, ForecastMethod.WeightedMovingAverage, new() { Weights = [1, 3] });

        Assert.Equal((1 * 14 + 3 * 16) / 4.0, r.NextForecast, 9);   // 15.5
    }

    [Fact]
    public void Exponential_smoothing_starts_from_the_first_actual()
    {
        var r = Forecaster.Forecast([10, 20, 30], ForecastMethod.ExponentialSmoothing, new() { Alpha = 0.5 });

        Assert.Equal(10, r.Points[1].Forecast!.Value);
        Assert.Equal(15, r.Points[2].Forecast!.Value);
        Assert.Equal(22.5, r.NextForecast);
        Assert.Equal(12.5, r.Mad);
        Assert.Equal(162.5, r.Mse);
        Assert.Equal(2, r.TrackingSignal, 9);   // (10 + 15) / 12.5
    }

    [Fact]
    public void Holt_follows_a_perfect_trend_with_no_error()
    {
        var r = Forecaster.Forecast(Linear, ForecastMethod.Holt, new() { Alpha = 0.5, Beta = 0.5 });

        Assert.Equal(18, r.NextForecast, 9);
        Assert.Equal(0, r.Mad, 9);
    }

    [Fact]
    public void Linear_trend_fits_the_least_squares_line()
    {
        var (a, b) = Forecaster.LinearFit([3, 5, 4, 8]);
        Assert.Equal(1.5, a, 9);
        Assert.Equal(1.4, b, 9);

        Assert.Equal(18, Forecaster.Forecast(Linear, ForecastMethod.LinearTrend).NextForecast, 9);
    }

    [Fact]
    public void Mape_skips_zero_demand_periods()
    {
        var r = Forecaster.Forecast([10, 0, 10], ForecastMethod.MovingAverage, new() { Periods = 1 });

        // Period 2 has zero demand, so only period 3 counts: |10 − 0| / 10 = 100%.
        Assert.Equal(2, r.ErrorCount);
        Assert.Equal(100, r.Mape, 9);
    }

    [Fact]
    public void Invalid_alpha_is_rejected()
    {
        Assert.Throws<ArgumentException>(() =>
            Forecaster.Forecast(Linear, ForecastMethod.ExponentialSmoothing, new() { Alpha = 1.5 }));
    }
}

public class ForecastComparisonTests
{
    private static readonly double[] Data = [112, 118, 132, 129, 121, 135, 148, 148, 136, 119, 104, 118];

    [Fact]
    public void Linear_trend_only_uses_earlier_periods()
    {
        var r = Forecaster.Forecast([10, 12, 14, 16], ForecastMethod.LinearTrend);

        Assert.True(r.Points[1].Forecast is null);          // can't fit a line through one period
        Assert.Equal(14, r.Points[2].Forecast!.Value, 9);   // line through 10, 12
        Assert.Equal(16, r.Points[3].Forecast!.Value, 9);   // line through 10, 12, 14
        Assert.Equal(18, r.NextForecast, 9);
    }

    [Fact]
    public void Linear_trend_forecast_never_sees_the_value_it_predicts()
    {
        // Changing period 6 must not change the forecast for period 6.
        double[] a = [10, 14, 11, 15, 12, 99], b = [10, 14, 11, 15, 12, -50];
        Assert.Equal(
            Forecaster.Forecast(a, ForecastMethod.LinearTrend).Points[5].Forecast!.Value,
            Forecaster.Forecast(b, ForecastMethod.LinearTrend).Points[5].Forecast!.Value, 12);
    }

    [Fact]
    public void Compare_scores_every_method_on_the_same_periods()
    {
        var results = Forecaster.Compare(Data, new() { Periods = 4, Weights = [1, 2, 3] });

        Assert.Equal(5, results.Count);
        Assert.True(results.All(r => r.ScoredFrom == 5));                    // MA(4) starts at period 5, the latest
        Assert.True(results.All(r => r.ErrorCount == Data.Length - 4));
    }

    [Fact]
    public void Compare_leaves_out_methods_whose_settings_do_not_fit()
    {
        var results = Forecaster.Compare([10, 12, 14], new() { Periods = 5 });   // MA(5) needs more data
        Assert.DoesNotContain(results, r => r.Method == ForecastMethod.MovingAverage);
    }
}
