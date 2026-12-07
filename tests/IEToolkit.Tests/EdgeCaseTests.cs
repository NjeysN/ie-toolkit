using IEToolkit.Core.Forecasting;
using IEToolkit.Core.Inventory;
using IEToolkit.Core.LineBalancing;
using IEToolkit.Core.Scheduling;

namespace IEToolkit.Tests;

/// <summary>
/// Boundary cases, input checks and less common outputs. Most of these were added because mutation
/// testing showed a planted bug in that spot went unnoticed.
/// </summary>
public class SchedulingEdgeCaseTests
{
    private static readonly Job[] Jobs = [new("A", 6, 8), new("B", 2, 6), new("C", 8, 18), new("D", 3, 15), new("E", 9, 23)];

    [Fact]
    public void Lpt_orders_longest_first()
    {
        Assert.Equal("E → C → A → D → B", SingleMachine.Schedule(Jobs, SingleMachineRule.LPT).SequenceText);
    }

    [Fact]
    public void Tardiness_and_jobs_in_system_measures()
    {
        var r = SingleMachine.Schedule(Jobs, SingleMachineRule.SPT);   // tardiness 0, 0, 3, 1, 5

        Assert.Equal(1.8, r.MeanTardiness, 9);
        Assert.Equal(5, r.MaxTardiness);
        Assert.Equal(65.0 / 28, r.AverageJobsInSystem, 9);
    }

    [Fact]
    public void Empty_schedule_has_zero_measures()
    {
        var r = SingleMachine.Schedule([], SingleMachineRule.EDD);

        Assert.Equal(0, r.MaxLateness);
        Assert.Equal(0, r.MaxTardiness);
        Assert.Equal(0, r.MeanTardiness);
        Assert.Equal(0, r.AverageJobsInSystem);
    }

    [Fact]
    public void Job_finishing_exactly_on_its_due_date_is_on_time()
    {
        var r = SingleMachine.Schedule([new Job("A", 5, 5), new Job("B", 5, 10)], SingleMachineRule.MooreHodgson);
        Assert.Equal(0, r.LateJobCount);
    }

    [Fact]
    public void Moore_hodgson_puts_late_jobs_last_in_due_date_order()
    {
        // EDD: A finishes on time; B and C would be late, so A (longest, first on ties) and then B are moved out.
        var r = SingleMachine.Schedule([new Job("A", 4, 4), new Job("B", 4, 5), new Job("C", 4, 6)], SingleMachineRule.MooreHodgson);
        Assert.Equal("C → A → B", r.SequenceText);
    }

    [Fact]
    public void Job_input_limits()
    {
        Assert.Equal(0, SingleMachine.Schedule([new Job("A", 0, 5)], SingleMachineRule.SPT).Makespan);   // zero time is allowed
        Assert.Throws<ArgumentException>(() => SingleMachine.Schedule([new Job("A", 1, 5, Weight: 0)], SingleMachineRule.WSPT));
        Assert.Throws<ArgumentException>(() => SingleMachine.Schedule([new Job(" ", 1, 5)], SingleMachineRule.SPT));
        Assert.Throws<ArgumentNullException>(() => SingleMachine.Schedule(null!, SingleMachineRule.SPT));
    }
}

public class FlowShopEdgeCaseTests
{
    private static readonly FlowShopJob[] TwoMachine =
        [new("A", [5, 2]), new("B", [3, 6]), new("C", [8, 4]), new("D", [10, 7]), new("E", [7, 12])];

    // Checked by hand: k = 1 gives J5 J1 J2 J4 J3 (makespan 43), k = 2 gives J2 J5 J1 J4 J3 (makespan 42).
    // Also reproduced by an independent Python implementation. The true optimum is 37: CDS is a heuristic.
    private static readonly FlowShopJob[] ThreeMachine =
        [new("J1", [3, 9, 4]), new("J2", [3, 1, 5]), new("J3", [7, 1, 6]), new("J4", [9, 5, 8]), new("J5", [2, 9, 3])];

    private static readonly FlowShopJob[] FourMachine =
        [new("J1", [2, 4, 7, 2]), new("J2", [5, 8, 9, 4]), new("J3", [6, 1, 3, 5]), new("J4", [6, 3, 5, 1]), new("J5", [9, 2, 1, 6])];

    [Fact]
    public void Cds_three_machine_example()
    {
        var r = FlowShop.Cds(ThreeMachine);

        Assert.Equal("J2 → J5 → J1 → J4 → J3", r.SequenceText);
        Assert.Equal(42, r.Makespan);
        Assert.Equal("CDS (best of 2 sub-problems, k = 2)", r.Method);
    }

    [Fact]
    public void Cds_four_machine_example()
    {
        var r = FlowShop.Cds(FourMachine);

        Assert.Equal("J1 → J3 → J2 → J5 → J4", r.SequenceText);
        Assert.Equal(41, r.Makespan);
    }

    [Fact]
    public void Idle_time_per_machine()
    {
        var r = FlowShop.Johnson(TwoMachine);   // makespan 35; M1 works 33, M2 works 31

        Assert.Equal(2, r.MachineCount);
        Assert.Equal(2, r.IdleTime(1));
        Assert.Equal(4, r.IdleTime(2));
    }

    [Fact]
    public void Empty_flow_shop()
    {
        Assert.Equal(0, FlowShop.Johnson([]).Makespan);
        Assert.Equal(0, FlowShop.Cds([]).MachineCount);
    }

    [Fact]
    public void Flow_shop_input_limits()
    {
        Assert.Equal(1, FlowShop.Evaluate([new FlowShopJob("A", [0, 1])]).Makespan);   // zero time is allowed
        Assert.Throws<ArgumentException>(() => FlowShop.Cds([new FlowShopJob("A", [1])]));
        Assert.Throws<ArgumentException>(() => FlowShop.Evaluate([new FlowShopJob("A", [1, -1])]));
        Assert.Throws<ArgumentException>(() => FlowShop.Evaluate([new FlowShopJob("", [1, 1])]));
        Assert.Throws<ArgumentNullException>(() => FlowShop.Evaluate(null!));
    }
}

public class LineBalancingEdgeCaseTests
{
    [Fact]
    public void Theoretical_minimum_on_an_exact_multiple_of_cycle_time()
    {
        var r = LineBalancer.Balance([new WorkTask("A", 10), new WorkTask("B", 10, "A"), new WorkTask("C", 10, "B")], 10,
            BalancingRule.LargestCandidate);

        Assert.Equal(3, r.TheoreticalMinStations);
        Assert.Equal(3, r.StationCount);
        Assert.Equal(1, r.Efficiency, 9);
    }

    [Fact]
    public void Stations_are_numbered_from_one_and_balance_delay_is_one_minus_efficiency()
    {
        WorkTask[] tasks = [new("A", 5), new("B", 3, "A"), new("C", 4, "A"), new("D", 3, "B"),
                            new("E", 6, "C"), new("F", 1, "C"), new("G", 4, "D", "E", "F"), new("H", 2, "G")];
        var r = LineBalancer.Balance(tasks, 10, BalancingRule.LargestCandidate);

        Assert.Equal("1 2 3", string.Join(" ", r.Stations.Select(s => s.Number)));
        Assert.Equal(1 - 28.0 / 30, r.BalanceDelay, 9);
    }

    [Fact]
    public void Task_exactly_as_long_as_the_cycle_time_fits()
    {
        Assert.Equal(1, LineBalancer.Balance([new WorkTask("A", 10)], 10, BalancingRule.LargestCandidate).StationCount);
    }

    [Fact]
    public void No_tasks_gives_no_stations()
    {
        var r = LineBalancer.Balance([], 10, BalancingRule.LargestCandidate);
        Assert.Equal(0, r.StationCount);
        Assert.Equal(0, r.Efficiency);
    }

    [Fact]
    public void Line_balancing_input_limits()
    {
        Assert.Equal(1, LineBalancer.Balance([new WorkTask("A", 0)], 10, BalancingRule.LargestCandidate).StationCount);
        Assert.Throws<ArgumentException>(() => LineBalancer.CycleTime(0, 10));
        Assert.Throws<ArgumentException>(() => LineBalancer.CycleTime(10, 0));
        Assert.Throws<ArgumentException>(() => LineBalancer.Balance([new WorkTask("A", 1)], 0, BalancingRule.LargestCandidate));
        Assert.Throws<ArgumentException>(() => LineBalancer.Balance([new WorkTask("A", -1)], 10, BalancingRule.LargestCandidate));
        Assert.Throws<ArgumentException>(() => LineBalancer.Balance([new WorkTask("A", 1), new WorkTask("A", 2)], 10, BalancingRule.LargestCandidate));
        Assert.Throws<ArgumentException>(() => LineBalancer.Balance([new WorkTask("", 1)], 10, BalancingRule.LargestCandidate));
    }
}

public class InventoryEdgeCaseTests
{
    [Fact]
    public void Cycle_time_between_orders()
    {
        Assert.Equal(0.2, InventoryModels.Eoq(1000, 10, 0.5).CycleTimeYears, 9);   // 5 orders a year
    }

    [Fact]
    public void Epq_purchase_cost_and_runs_per_year()
    {
        var r = InventoryModels.Epq(1000, 10, 0.5, 2000, unitPrice: 3);

        Assert.Equal(3000, r.PurchaseCost);
        Assert.Equal(1000 / Math.Sqrt(80000), r.OrdersPerYear, 9);
    }

    [Fact]
    public void Eoq_landing_exactly_on_the_next_break_uses_the_lower_price()
    {
        // H = 10% of 10 = 1, so EOQ = √(2 · 12500 · 10 / 1) = 500 exactly, which already qualifies for price 9.
        var r = InventoryModels.QuantityDiscount(12500, 10, 0.1, [new PriceBreak(0, 10), new PriceBreak(500, 9)]);

        Assert.Equal(500, r.Options[0].Eoq, 9);
        Assert.False(r.Options[0].Feasible);
        Assert.True(r.Options[0].Cost is null);
        Assert.Equal(9, r.Best.Break.UnitPrice);
    }

    [Fact]
    public void Zero_values_that_make_sense_are_allowed()
    {
        Assert.Equal(0, InventoryModels.ReorderPoint(0, 0, 0, 0.95).ReorderPoint);
        Assert.Equal(100, InventoryModels.Newsvendor(100, 0, 4, 1).Quantity, 9);
    }

    [Fact]
    public void Inventory_input_limits()
    {
        Assert.Throws<ArgumentException>(() => InventoryModels.Eoq(1000, 10, 0));
        Assert.Throws<ArgumentException>(() => InventoryModels.Eoq(-1, 10, 1));
        Assert.Throws<ArgumentException>(() => InventoryModels.CostAt(0, 1000, 10, 1));
        Assert.Throws<ArgumentException>(() => InventoryModels.Epq(1000, 10, 0, 2000));
        Assert.Throws<ArgumentException>(() => InventoryModels.Epq(1000, 10, 1, 1000));   // p must be greater than D
        Assert.Throws<ArgumentException>(() => InventoryModels.QuantityDiscount(1000, 10, 0.2, []));
        Assert.Throws<ArgumentException>(() => InventoryModels.QuantityDiscount(1000, 10, 0, [new PriceBreak(0, 5)]));
        Assert.Throws<ArgumentException>(() => InventoryModels.QuantityDiscount(1000, 10, 0.2, [new PriceBreak(0, 0)]));
        Assert.Throws<ArgumentException>(() => InventoryModels.QuantityDiscount(1000, 10, 0.2, [new PriceBreak(-1, 5)]));
        Assert.Throws<ArgumentException>(() => InventoryModels.ReorderPoint(-1, 4, 5, 0.95));
        Assert.Throws<ArgumentException>(() => InventoryModels.ReorderPoint(20, -1, 5, 0.95));
        Assert.Throws<ArgumentException>(() => InventoryModels.ReorderPoint(20, 4, -1, 0.95));
        Assert.Throws<ArgumentException>(() => InventoryModels.ReorderPoint(20, 4, 5, 1));
        Assert.Throws<ArgumentException>(() => InventoryModels.Newsvendor(100, -1, 4, 1));
        Assert.Throws<ArgumentException>(() => InventoryModels.Newsvendor(100, 20, 0, 1));
        Assert.Throws<ArgumentException>(() => InventoryModels.Newsvendor(100, 20, 4, 0));
    }
}

public class ForecastingEdgeCaseTests
{
    [Fact]
    public void All_accuracy_measures_on_uneven_errors()
    {
        // F2 = 10, F3 = 15. Errors 10 (50% of 20) and 25 (62.5% of 40).
        var r = Forecaster.Forecast([10, 20, 40], ForecastMethod.ExponentialSmoothing, new() { Alpha = 0.5 });

        Assert.Equal(17.5, r.Bias, 9);
        Assert.Equal(17.5, r.Mad, 9);
        Assert.Equal(362.5, r.Mse, 9);
        Assert.Equal(56.25, r.Mape, 9);
        Assert.Equal(2, r.TrackingSignal, 9);
    }

    [Fact]
    public void Tracking_signal_is_zero_when_there_is_no_error()
    {
        var r = Forecaster.Forecast([10, 12, 14, 16], ForecastMethod.Holt, new() { Alpha = 0.5, Beta = 0.5 });
        Assert.Equal(0, r.TrackingSignal, 9);
    }

    [Fact]
    public void Periods_are_numbered_from_one_including_the_next_period()
    {
        var r = Forecaster.Forecast([10, 12, 14], ForecastMethod.MovingAverage, new() { Periods = 2 });

        Assert.Equal(1, r.Points[0].Period);
        Assert.Equal(4, r.Points[^1].Period);
        Assert.True(r.Points[^1].Actual is null);
    }

    [Fact]
    public void Window_as_long_as_the_data_only_forecasts_the_next_period()
    {
        var r = Forecaster.Forecast([10, 20], ForecastMethod.MovingAverage, new() { Periods = 2 });

        Assert.Equal(15, r.NextForecast);
        Assert.Equal(0, r.ErrorCount);
        Assert.Equal(0, r.Mad);
    }

    [Fact]
    public void Smoothing_constant_limits()
    {
        Assert.Equal(20, Forecaster.Forecast([10, 20], ForecastMethod.ExponentialSmoothing, new() { Alpha = 1 }).NextForecast);
        Assert.Throws<ArgumentException>(() => Forecaster.Forecast([10, 20], ForecastMethod.ExponentialSmoothing, new() { Alpha = 0 }));
        Assert.Throws<ArgumentException>(() => Forecaster.Forecast([10, 20], ForecastMethod.Holt, new() { Alpha = 0.5, Beta = 1.1 }));
    }

    [Fact]
    public void Forecasting_input_limits()
    {
        Assert.Throws<ArgumentNullException>(() => Forecaster.Forecast(null!, ForecastMethod.MovingAverage));
        Assert.Throws<ArgumentException>(() => Forecaster.Forecast([10], ForecastMethod.MovingAverage));
        Assert.Throws<ArgumentException>(() => Forecaster.Forecast([10, 20], ForecastMethod.MovingAverage, new() { Periods = 0 }));
        Assert.Throws<ArgumentException>(() => Forecaster.Forecast([10, 20], ForecastMethod.MovingAverage, new() { Periods = 3 }));
        Assert.Equal(20, Forecaster.Forecast([10, 20], ForecastMethod.WeightedMovingAverage, new() { Weights = [5] }).NextForecast);
        Assert.Equal(15, Forecaster.Forecast([10, 20], ForecastMethod.WeightedMovingAverage, new() { Weights = [1, 1] }).NextForecast);
        Assert.Throws<ArgumentException>(() => Forecaster.Forecast([10, 20], ForecastMethod.WeightedMovingAverage, new() { Weights = [] }));
        Assert.Throws<ArgumentException>(() => Forecaster.Forecast([10, 20], ForecastMethod.WeightedMovingAverage, new() { Weights = [1, 1, 1] }));
        Assert.Throws<ArgumentException>(() => Forecaster.Forecast([10, 20], ForecastMethod.WeightedMovingAverage, new() { Weights = [-1, 2] }));
        Assert.Throws<ArgumentException>(() => Forecaster.Forecast([10, 20], ForecastMethod.WeightedMovingAverage, new() { Weights = [0, 0] }));
    }
}
