using IEToolkit.Core.LineBalancing;

namespace IEToolkit.Tests.LineBalancing;

public class OptimalBalanceTests
{
    private static readonly WorkTask[] Tasks =
    [
        new("A", 5), new("B", 3, "A"), new("C", 4, "A"), new("D", 3, "B"),
        new("E", 6, "C"), new("F", 1, "C"), new("G", 4, "D", "E", "F"), new("H", 2, "G"),
    ];

    [Fact]
    public void Optimum_for_the_example_is_three_stations()
    {
        var r = LineBalancer.BalanceOptimal(Tasks, 10);

        Assert.True(r.IsOptimal);
        Assert.Equal(3, r.StationCount);
        AssertFeasible(Tasks, r, 10);
    }

    [Fact]
    public void Optimum_shows_the_gap_left_by_a_heuristic()
    {
        int heuristic = LineBalancer.Balance(Tasks, 10, BalancingRule.MostFollowers).StationCount;
        int optimum = LineBalancer.BalanceOptimal(Tasks, 10).StationCount;

        Assert.Equal(4, heuristic);
        Assert.Equal(3, optimum);
    }

    [Fact]
    public void Optimum_matches_an_exhaustive_search_on_random_problems()
    {
        // Independent check: every valid task order, each filled into stations greedily (open a new station
        // when the next task doesn't fit). Any optimal balance, listed station by station, is one of these
        // orders, so the smallest result over all orders is the true optimum.
        var rng = new Random(21);
        for (int k = 0; k < 40; k++)
        {
            var tasks = RandomTasks(rng, 7);
            double cycle = rng.Next(9, 16);

            int exhaustive = TopologicalOrders(tasks).Min(order => NextFitStations(order, cycle));
            var optimal = LineBalancer.BalanceOptimal(tasks, cycle);

            Assert.Equal(exhaustive, optimal.StationCount);
            AssertFeasible(tasks, optimal, cycle);
        }
    }

    [Fact]
    public void Optimum_is_never_worse_than_any_rule_or_better_than_the_lower_bound()
    {
        var rng = new Random(22);
        for (int k = 0; k < 40; k++)
        {
            var tasks = RandomTasks(rng, 14);
            double cycle = rng.Next(10, 20);
            var optimal = LineBalancer.BalanceOptimal(tasks, cycle);

            Assert.True(optimal.StationCount >= optimal.TheoreticalMinStations);
            foreach (var rule in Enum.GetValues<BalancingRule>())
                Assert.True(optimal.StationCount <= LineBalancer.Balance(tasks, cycle, rule).StationCount);
            AssertFeasible(tasks, optimal, cycle);
        }
    }

    [Fact]
    public void Exact_solver_limits()
    {
        Assert.Equal(0, LineBalancer.BalanceOptimal([], 10).StationCount);
        var tooMany = Enumerable.Range(0, LineBalancer.MaxExactTasks + 1).Select(i => new WorkTask($"T{i}", 1)).ToList();
        Assert.Throws<ArgumentException>(() => LineBalancer.BalanceOptimal(tooMany, 10));
    }

    private static List<WorkTask> RandomTasks(Random rng, int n)
    {
        var tasks = new List<WorkTask>();
        for (int i = 0; i < n; i++)
        {
            var preds = Enumerable.Range(0, i).Where(_ => rng.NextDouble() < 0.25).Select(j => $"T{j}").ToArray();
            tasks.Add(new WorkTask($"T{i}", rng.Next(1, 9), preds));
        }
        return tasks;
    }

    private static int NextFitStations(List<WorkTask> order, double cycle)
    {
        int stations = 1;
        double load = 0;
        foreach (var t in order)
        {
            if (load + t.Time > cycle + 1e-9) { stations++; load = 0; }
            load += t.Time;
        }
        return stations;
    }

    private static IEnumerable<List<WorkTask>> TopologicalOrders(List<WorkTask> tasks)
    {
        IEnumerable<List<WorkTask>> Extend(List<WorkTask> done)
        {
            if (done.Count == tasks.Count) { yield return done; yield break; }
            foreach (var t in tasks)
                if (!done.Contains(t) && t.Predecessors.All(p => done.Any(d => d.Id == p)))
                    foreach (var order in Extend([.. done, t]))
                        yield return order;
        }
        return Extend([]);
    }

    private static void AssertFeasible(IReadOnlyList<WorkTask> tasks, BalanceResult r, double cycle)
    {
        var order = r.Stations.SelectMany(s => s.Tasks).Select(t => t.Id).ToList();
        Assert.Equal(tasks.Count, order.Distinct().Count());
        Assert.True(r.Stations.All(s => s.Time <= cycle + 1e-9));
        Assert.True(tasks.All(t => t.Predecessors.All(p => order.IndexOf(p) < order.IndexOf(t.Id))));
        Assert.Equal(string.Join(" ", Enumerable.Range(1, r.StationCount)),
            string.Join(" ", r.Stations.Select(s => s.Number)));
    }
}
