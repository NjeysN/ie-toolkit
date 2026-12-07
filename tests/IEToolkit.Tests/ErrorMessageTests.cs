using IEToolkit.Core.Forecasting;
using IEToolkit.Core.Inventory;
using IEToolkit.Core.LineBalancing;
using IEToolkit.Core.Statistics;
using IEToolkit.Core.Text;

namespace IEToolkit.Tests;

/// <summary>
/// The error message must name the real problem. Several inputs would still fail later without their own
/// check, but with a misleading message (for example "Quantity must be positive" when the demand is wrong).
/// Mutation testing found these, so the messages are tested too.
/// </summary>
public class ErrorMessageTests
{
    private static void Says(string expected, Action act)
    {
        var ex = Assert.Throws<ArgumentException>(act);
        Assert.True(ex.Message.Contains(expected), $"Message \"{ex.Message}\" should mention \"{expected}\"");
    }

    [Fact]
    public void Inventory_messages_name_the_wrong_input()
    {
        Says("Demand", () => InventoryModels.Eoq(0, 10, 1));
        Says("Order cost", () => InventoryModels.Eoq(1000, 0, 1));
        Says("Demand", () => InventoryModels.Epq(0, 10, 1, 2000));
        Says("Setup cost", () => InventoryModels.Epq(1000, 0, 1, 2000));
        Says("Demand", () => InventoryModels.QuantityDiscount(0, 10, 0.2, [new PriceBreak(0, 5)]));
        Says("Order cost", () => InventoryModels.QuantityDiscount(1000, 0, 0.2, [new PriceBreak(0, 5)]));
        Says("Demand", () => InventoryModels.CostAt(100, 0, 10, 1));
        Says("Underage cost", () => InventoryModels.Newsvendor(100, 20, 0, 1));
        Says("Overage cost", () => InventoryModels.Newsvendor(100, 20, 4, 0));
        Says("Prices must be positive", () => InventoryModels.QuantityDiscount(1000, 10, 0.2, [new PriceBreak(0, 5), new PriceBreak(100, 0)]));
    }

    [Fact]
    public void Line_balancing_messages_name_the_wrong_input()
    {
        Says("Cycle time must be positive", () => LineBalancer.Balance([new WorkTask("A", 1)], 0, BalancingRule.LargestCandidate));
        Says("used twice", () => LineBalancer.Balance([new WorkTask("A", 1), new WorkTask("A", 2)], 10, BalancingRule.LargestCandidate));
        Says("doesn't exist", () => LineBalancer.Balance([new WorkTask("A", 1, "Z")], 10, BalancingRule.LargestCandidate));
    }

    [Fact]
    public void Ambiguous_number_message_explains_the_rule()
    {
        Says("ambiguous", () => NumberList.Parse("1.234,5"));
    }

    [Fact]
    public void Probability_limits_for_the_normal_distribution()
    {
        Says("between 0 and 1", () => Normal.InverseCdf(0));
        Says("between 0 and 1", () => Normal.InverseCdf(1));
    }

    [Fact]
    public void Forecasting_edge_inputs()
    {
        Says("at least 2 periods", () => Forecaster.Forecast([10], ForecastMethod.ExponentialSmoothing));
        Assert.True(double.IsNaN(Forecaster.Forecast([0, 0, 0], ForecastMethod.MovingAverage, new() { Periods = 1 }).Mape));
        Assert.Equal(20, Forecaster.Forecast([10, 20], ForecastMethod.WeightedMovingAverage, new() { Weights = [0, 1] }).NextForecast);
    }
}
