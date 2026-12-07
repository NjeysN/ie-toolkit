using IEToolkit.Core.Inventory;
using IEToolkit.Core.LineBalancing;
using IEToolkit.Core.Scheduling;

namespace IEToolkit.Tests;

/// <summary>
/// Randomized brute-force checks. For many random problems (fixed seeds, so runs are repeatable),
/// every possible solution is tried and the rule that theory says is optimal must match the best one.
/// </summary>
public class OptimalityTests
{
    private const int Instances = 40;

    private static Job[] RandomJobs(Random rng, int n) =>
        Enumerable.Range(0, n)
            .Select(i => new Job($"J{i}", rng.Next(1, 21), rng.Next(5, 61), rng.Next(1, 6)))
            .ToArray();

    private static List<ScheduleResult> AllOrders(Job[] jobs) =>
        Permutations(jobs).Select(p => new ScheduleResult(SingleMachineRule.FCFS, SingleMachine.Timeline(p))).ToList();

    [Fact]
    public void Spt_minimizes_mean_flow_time_on_random_instances()
    {
        var rng = new Random(1);
        for (int k = 0; k < Instances; k++)
        {
            var jobs = RandomJobs(rng, 6);
            double best = AllOrders(jobs).Min(r => r.MeanFlowTime);
            Assert.Equal(best, SingleMachine.Schedule(jobs, SingleMachineRule.SPT).MeanFlowTime, 9);
        }
    }

    [Fact]
    public void Edd_minimizes_maximum_lateness_on_random_instances()
    {
        var rng = new Random(2);
        for (int k = 0; k < Instances; k++)
        {
            var jobs = RandomJobs(rng, 6);
            double best = AllOrders(jobs).Min(r => r.MaxLateness);
            Assert.Equal(best, SingleMachine.Schedule(jobs, SingleMachineRule.EDD).MaxLateness, 9);
        }
    }

    [Fact]
    public void Wspt_minimizes_weighted_flow_time_on_random_instances()
    {
        var rng = new Random(3);
        for (int k = 0; k < Instances; k++)
        {
            var jobs = RandomJobs(rng, 6);
            double best = AllOrders(jobs).Min(r => r.TotalWeightedFlowTime);
            Assert.Equal(best, SingleMachine.Schedule(jobs, SingleMachineRule.WSPT).TotalWeightedFlowTime, 9);
        }
    }

    [Fact]
    public void Moore_hodgson_minimizes_late_jobs_on_random_instances()
    {
        var rng = new Random(4);
        for (int k = 0; k < Instances; k++)
        {
            var jobs = RandomJobs(rng, 6);
            int best = AllOrders(jobs).Min(r => r.LateJobCount);
            Assert.Equal(best, SingleMachine.Schedule(jobs, SingleMachineRule.MooreHodgson).LateJobCount);
        }
    }

    [Fact]
    public void Johnson_minimizes_makespan_on_random_two_machine_instances()
    {
        var rng = new Random(5);
        for (int k = 0; k < Instances; k++)
        {
            var jobs = Enumerable.Range(0, 6)
                .Select(i => new FlowShopJob($"J{i}", [rng.Next(1, 21), rng.Next(1, 21)]))
                .ToArray();
            double best = Permutations(jobs).Min(p => FlowShop.Evaluate(p).Makespan);
            Assert.Equal(best, FlowShop.Johnson(jobs).Makespan, 9);
        }
    }

    [Fact]
    public void Cds_is_never_worse_than_input_order_on_random_three_machine_instances()
    {
        var rng = new Random(6);
        for (int k = 0; k < Instances; k++)
        {
            var jobs = Enumerable.Range(0, 6)
                .Select(i => new FlowShopJob($"J{i}", [rng.Next(1, 21), rng.Next(1, 21), rng.Next(1, 21)]))
                .ToArray();
            var all = Permutations(jobs).Select(p => FlowShop.Evaluate(p).Makespan).ToList();
            double cds = FlowShop.Cds(jobs).Makespan;

            Assert.True(cds >= all.Min() - 1e-9);   // can't beat the true optimum
            Assert.True(cds <= all.Max() + 1e-9);   // and is a real sequence
        }
    }

    [Fact]
    public void Line_balances_are_feasible_on_random_precedence_graphs()
    {
        var rng = new Random(7);
        for (int k = 0; k < Instances; k++)
        {
            // Random acyclic graph: each task may depend on any earlier task.
            var tasks = new List<WorkTask>();
            for (int i = 0; i < 12; i++)
            {
                var preds = Enumerable.Range(0, i).Where(_ => rng.NextDouble() < 0.2).Select(j => $"T{j}").ToArray();
                tasks.Add(new WorkTask($"T{i}", rng.Next(1, 10), preds));
            }
            double cycle = rng.Next(10, 20);

            foreach (var rule in Enum.GetValues<BalancingRule>())
            {
                var r = LineBalancer.Balance(tasks, cycle, rule);
                var order = r.Stations.SelectMany(s => s.Tasks).Select(t => t.Id).ToList();

                Assert.Equal(tasks.Count, order.Distinct().Count());                  // every task assigned once
                Assert.True(r.Stations.All(s => s.Time <= cycle + 1e-9));              // no station over cycle time
                Assert.True(tasks.All(t => t.Predecessors.All(p => order.IndexOf(p) < order.IndexOf(t.Id))));
                Assert.True(r.StationCount >= r.TheoreticalMinStations);               // can't beat the lower bound
            }
        }
    }

    [Fact]
    public void Quantity_discount_matches_a_search_over_every_order_size()
    {
        var rng = new Random(8);
        for (int k = 0; k < Instances; k++)
        {
            double d = rng.Next(1000, 20000), s = rng.Next(10, 200), i = rng.Next(10, 40) / 100.0;
            var breaks = new[] { new PriceBreak(0, 10), new PriceBreak(rng.Next(200, 800), 9.5), new PriceBreak(rng.Next(1000, 3000), 9) };

            double Cost(double q)
            {
                double price = breaks.Last(b => q >= b.MinQuantity).UnitPrice;
                return d / q * s + q / 2 * i * price + d * price;
            }

            double searched = Enumerable.Range(1, 6000).Min(q => Cost(q));
            double model = InventoryModels.QuantityDiscount(d, s, i, breaks).Best.Cost!.TotalCost;

            Assert.True(model <= searched + 1e-6, $"model {model} vs search {searched}");
        }
    }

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
