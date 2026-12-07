using IEToolkit.Core.Forecasting;
using IEToolkit.Core.Inventory;
using IEToolkit.Core.LineBalancing;
using IEToolkit.Core.Scheduling;
using IEToolkit.Core.Statistics;

namespace IEToolkit.Verification;

/// <summary>A known answer the library must reproduce.</summary>
/// <param name="Module">Scheduling, Line balancing, ...</param>
/// <param name="What">What is checked, in plain words.</param>
/// <param name="Source">Where the expected value comes from.</param>
/// <param name="Expected">The correct answer.</param>
/// <param name="Compute">Runs the library and returns its answer.</param>
/// <param name="Tolerance">Allowed difference for decimal results.</param>
public sealed record Check(string Module, string What, string Source, double Expected, Func<double> Compute, double Tolerance = 1e-6);

/// <summary>One finished check.</summary>
public sealed record CheckResult(Check Check, double? Actual, string? Error)
{
    public bool Passed => Actual is { } a && Math.Abs(a - Check.Expected) <= Check.Tolerance;
}

/// <summary>
/// The single list of known answers. The xUnit project runs every entry as a test, and the website's
/// Verification page runs the same entries live, so the two can never disagree.
/// </summary>
public static class KnownAnswers
{
    private static readonly Job[] Jobs = [new("A", 6, 8), new("B", 2, 6), new("C", 8, 18), new("D", 3, 15), new("E", 9, 23)];
    private static readonly FlowShopJob[] TwoMachine =
        [new("A", [5, 2]), new("B", [3, 6]), new("C", [8, 4]), new("D", [10, 7]), new("E", [7, 12])];
    private static readonly WorkTask[] Tasks =
    [
        new("A", 5), new("B", 3, "A"), new("C", 4, "A"), new("D", 3, "B"),
        new("E", 6, "C"), new("F", 1, "C"), new("G", 4, "D", "E", "F"), new("H", 2, "G"),
    ];
    private static readonly PriceBreak[] Breaks = [new(0, 5.00), new(1000, 4.80), new(2000, 4.75)];

    private const string Hand = "Solved by hand";

    public static IReadOnlyList<Check> All { get; } =
    [
        new("Scheduling", "SPT mean flow time, 5 jobs", Hand, 13,
            () => SingleMachine.Schedule(Jobs, SingleMachineRule.SPT).MeanFlowTime),
        new("Scheduling", "SPT total tardiness", Hand, 9,
            () => SingleMachine.Schedule(Jobs, SingleMachineRule.SPT).TotalTardiness),
        new("Scheduling", "EDD maximum lateness", Hand, 5,
            () => SingleMachine.Schedule(Jobs, SingleMachineRule.EDD).MaxLateness),
        new("Scheduling", "EDD mean flow time", Hand, 13.6,
            () => SingleMachine.Schedule(Jobs, SingleMachineRule.EDD).MeanFlowTime),
        new("Scheduling", "Moore–Hodgson late jobs", Hand, 1,
            () => SingleMachine.Schedule(Jobs, SingleMachineRule.MooreHodgson).LateJobCount),
        new("Scheduling", "Johnson's rule makespan, 2 machines", Hand + ", confirmed by trying all 120 orders", 35,
            () => FlowShop.Johnson(TwoMachine).Makespan),

        new("Line balancing", "Cycle time: 28,800 s ÷ 600 units", "Arithmetic", 48,
            () => LineBalancer.CycleTime(28800, 600)),
        new("Line balancing", "Largest Candidate Rule: stations", Hand, 3,
            () => LineBalancer.Balance(Tasks, 10, BalancingRule.LargestCandidate).StationCount),
        new("Line balancing", "Efficiency: 28 ÷ (3 × 10)", Hand, 28.0 / 30,
            () => LineBalancer.Balance(Tasks, 10, BalancingRule.LargestCandidate).Efficiency),
        new("Line balancing", "Positional weight of task C: 4 + 6 + 1 + 4 + 2", Hand, 17,
            () => LineBalancer.PositionalWeights(Tasks)["C"]),
        new("Line balancing", "Most following tasks: stations", Hand, 4,
            () => LineBalancer.Balance(Tasks, 10, BalancingRule.MostFollowers).StationCount),

        new("Inventory", "EOQ: D = 1000, S = 10, H = 0.5", "√(2·1000·10 / 0.5) = 200", 200,
            () => InventoryModels.Eoq(1000, 10, 0.5).Quantity),
        new("Inventory", "EOQ total cost", "1000/200·10 + 200/2·0.5", 100,
            () => InventoryModels.Eoq(1000, 10, 0.5).TotalCost),
        new("Inventory", "EPQ with p = 2000", "√80,000", Math.Sqrt(80000),
            () => InventoryModels.Epq(1000, 10, 0.5, 2000).Quantity),
        new("Inventory", "Quantity discount: best order size", "Classic textbook example (D = 5000, S = 49, i = 20%)", 1000,
            () => InventoryModels.QuantityDiscount(5000, 49, 0.2, Breaks).Best.Quantity),
        new("Inventory", "Quantity discount: best total cost", "Same textbook example", 24725,
            () => InventoryModels.QuantityDiscount(5000, 49, 0.2, Breaks).Best.Cost!.TotalCost),
        new("Inventory", "z for 95% service level", "Standard normal table", 1.644854,
            () => Normal.InverseCdf(0.95), 1e-5),
        new("Inventory", "z for 97.5% service level", "Standard normal table", 1.959964,
            () => Normal.InverseCdf(0.975), 1e-5),
        new("Inventory", "Reorder point: d = 20, L = 4, σ = 5, 95%", "80 + 1.6449 · 5 · 2", 96.4485,
            () => InventoryModels.ReorderPoint(20, 4, 5, 0.95).ReorderPoint, 1e-3),
        new("Inventory", "Newsvendor: μ = 100, σ = 20, Cu = 4, Co = 1", "100 + 0.8416 · 20", 116.832,
            () => InventoryModels.Newsvendor(100, 20, 4, 1).Quantity, 1e-2),

        new("Forecasting", "3-period moving average of 10, 12, 14", "(10 + 12 + 14) ÷ 3", 12,
            () => Forecaster.Forecast([10, 12, 14, 16], ForecastMethod.MovingAverage, new() { Periods = 3 }).Points[3].Forecast!.Value),
        new("Forecasting", "Exponential smoothing, α = 0.5, next forecast", "10 → 15 → 22.5", 22.5,
            () => Forecaster.Forecast([10, 20, 30], ForecastMethod.ExponentialSmoothing, new() { Alpha = 0.5 }).NextForecast),
        new("Forecasting", "Exponential smoothing MAD", "(10 + 15) ÷ 2", 12.5,
            () => Forecaster.Forecast([10, 20, 30], ForecastMethod.ExponentialSmoothing, new() { Alpha = 0.5 }).Mad),
        new("Forecasting", "Holt's method on a perfect trend", "10, 12, 14, 16 → 18", 18,
            () => Forecaster.Forecast([10, 12, 14, 16], ForecastMethod.Holt, new() { Alpha = 0.5, Beta = 0.5 }).NextForecast),
        new("Forecasting", "Least-squares slope of 3, 5, 4, 8", "Σ(t−t̄)(y−ȳ) ÷ Σ(t−t̄)² = 7 ÷ 5", 1.4,
            () => Forecaster.LinearFit([3, 5, 4, 8]).Slope),
    ];

    public static List<CheckResult> RunAll() => All.Select(Run).ToList();

    private static CheckResult Run(Check c)
    {
        try { return new CheckResult(c, c.Compute(), null); }
        catch (Exception ex) { return new CheckResult(c, null, ex.Message); }
    }
}

/// <summary>Result of one brute-force experiment.</summary>
public sealed record BruteForceResult(string Claim, int Instances, int Matches, long SolutionsTried);

/// <summary>
/// Generates random problems, tries every possible job order, and checks that the rule theory calls
/// optimal finds the true best answer every time.
/// </summary>
public static class BruteForce
{
    public static List<BruteForceResult> Run(int instances, int seed)
    {
        var rng = new Random(seed);
        int spt = 0, edd = 0, wspt = 0, mh = 0, johnson = 0;
        long tried = 0;

        for (int k = 0; k < instances; k++)
        {
            var jobs = Enumerable.Range(0, 6)
                .Select(i => new Job($"J{i}", rng.Next(1, 21), rng.Next(5, 61), rng.Next(1, 6))).ToArray();
            var all = Permutations(jobs).Select(p => new ScheduleResult(SingleMachineRule.FCFS, SingleMachine.Timeline(p))).ToList();
            tried += all.Count;

            if (Same(all.Min(r => r.MeanFlowTime), SingleMachine.Schedule(jobs, SingleMachineRule.SPT).MeanFlowTime)) spt++;
            if (Same(all.Min(r => r.MaxLateness), SingleMachine.Schedule(jobs, SingleMachineRule.EDD).MaxLateness)) edd++;
            if (Same(all.Min(r => r.TotalWeightedFlowTime), SingleMachine.Schedule(jobs, SingleMachineRule.WSPT).TotalWeightedFlowTime)) wspt++;
            if (all.Min(r => r.LateJobCount) == SingleMachine.Schedule(jobs, SingleMachineRule.MooreHodgson).LateJobCount) mh++;

            var flow = Enumerable.Range(0, 6).Select(i => new FlowShopJob($"J{i}", [rng.Next(1, 21), rng.Next(1, 21)])).ToArray();
            var makespans = Permutations(flow).Select(p => FlowShop.Evaluate(p).Makespan).ToList();
            tried += makespans.Count;
            if (Same(makespans.Min(), FlowShop.Johnson(flow).Makespan)) johnson++;
        }

        return
        [
            new("SPT gives the lowest mean flow time", instances, spt, tried / 2),
            new("EDD gives the lowest maximum lateness", instances, edd, tried / 2),
            new("WSPT gives the lowest weighted flow time", instances, wspt, tried / 2),
            new("Moore–Hodgson gives the fewest late jobs", instances, mh, tried / 2),
            new("Johnson's rule gives the shortest makespan (2 machines)", instances, johnson, tried / 2),
        ];
    }

    private static bool Same(double a, double b) => Math.Abs(a - b) < 1e-9;

    private static IEnumerable<List<T>> Permutations<T>(IReadOnlyList<T> items)
    {
        if (items.Count <= 1) { yield return [.. items]; yield break; }
        for (int i = 0; i < items.Count; i++)
        {
            var rest = items.Where((_, idx) => idx != i).ToList();
            foreach (var p in Permutations(rest))
                yield return [items[i], .. p];
        }
    }
}
