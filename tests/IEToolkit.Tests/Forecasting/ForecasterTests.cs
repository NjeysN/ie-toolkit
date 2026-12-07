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
