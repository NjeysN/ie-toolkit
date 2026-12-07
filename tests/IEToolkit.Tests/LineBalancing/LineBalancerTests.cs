using IEToolkit.Core.LineBalancing;

namespace IEToolkit.Tests.LineBalancing;

public class LineBalancerTests
{
    // Eight tasks, total work content 28, cycle time 10. Solved by hand.
    private static readonly WorkTask[] Tasks =
    [
        new("A", 5),
        new("B", 3, "A"),
        new("C", 4, "A"),
        new("D", 3, "B"),
        new("E", 6, "C"),
        new("F", 1, "C"),
        new("G", 4, "D", "E", "F"),
        new("H", 2, "G"),
    ];

    private static string Layout(BalanceResult r) =>
        string.Join(" | ", r.Stations.Select(s => string.Concat(s.Tasks.Select(t => t.Id))));

    [Fact]
    public void Cycle_time_is_available_time_over_demand()
    {
        Assert.Equal(48, LineBalancer.CycleTime(480 * 60, 600));
    }

    [Fact]
    public void Largest_candidate_rule_reaches_the_theoretical_minimum()
    {
        var r = LineBalancer.Balance(Tasks, 10, BalancingRule.LargestCandidate);

        Assert.Equal("ACF | EB | DGH", Layout(r));
        Assert.Equal(3, r.TheoreticalMinStations);
        Assert.Equal(28.0 / 30, r.Efficiency, 9);
        Assert.Equal(2, r.TotalIdleTime);
        Assert.Equal(Math.Sqrt(2), r.SmoothnessIndex, 9);
    }

    [Fact]
    public void Positional_weights_add_all_successor_times()
    {
        var w = LineBalancer.PositionalWeights(Tasks);

        Assert.Equal(28, w["A"]);
        Assert.Equal(12, w["B"]);
        Assert.Equal(17, w["C"]);
        Assert.Equal(7, w["F"]);
        Assert.Equal(2, w["H"]);
    }

    [Fact]
    public void Ranked_positional_weight_breaks_ties_by_input_order()
    {
        var r = LineBalancer.Balance(Tasks, 10, BalancingRule.RankedPositionalWeight);
        Assert.Equal("ACF | BE | DGH", Layout(r));
    }

    [Fact]
    public void Most_followers_can_need_more_stations()
    {
        var r = LineBalancer.Balance(Tasks, 10, BalancingRule.MostFollowers);

        Assert.Equal("ACF | BD | EG | H", Layout(r));
        Assert.Equal(4, r.StationCount);
    }

    [Fact]
    public void Every_station_respects_cycle_time_and_precedence()
    {
        foreach (var rule in Enum.GetValues<BalancingRule>())
        {
            var r = LineBalancer.Balance(Tasks, 10, rule);
            var order = r.Stations.SelectMany(s => s.Tasks).Select(t => t.Id).ToList();

            Assert.True(r.Stations.All(s => s.Time <= 10));
            Assert.True(Tasks.All(t => t.Predecessors.All(p => order.IndexOf(p) < order.IndexOf(t.Id))), $"{rule} broke precedence");
        }
    }

    [Fact]
    public void Task_longer_than_cycle_time_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => LineBalancer.Balance(Tasks, 5.5, BalancingRule.LargestCandidate));
    }

    [Fact]
    public void Precedence_loop_is_rejected()
    {
        WorkTask[] loop = [new("A", 1, "B"), new("B", 1, "A")];
        Assert.Throws<ArgumentException>(() => LineBalancer.Balance(loop, 5, BalancingRule.LargestCandidate));
    }

    [Fact]
    public void Unknown_predecessor_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => LineBalancer.Balance([new WorkTask("A", 1, "Z")], 5, BalancingRule.LargestCandidate));
    }
}
