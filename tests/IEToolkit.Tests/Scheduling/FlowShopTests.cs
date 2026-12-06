using IEToolkit.Core.Scheduling;

namespace IEToolkit.Tests.Scheduling;

public class FlowShopTests
{
    // Two-machine example: (time on M1, time on M2). Solved by hand.
    private static readonly FlowShopJob[] TwoMachine =
    [
        new("A", [5, 2]),
        new("B", [3, 6]),
        new("C", [8, 4]),
        new("D", [10, 7]),
        new("E", [7, 12]),
    ];

    [Fact]
    public void Johnson_gives_textbook_sequence_and_makespan()
    {
        var r = FlowShop.Johnson(TwoMachine);

        Assert.Equal("B → E → D → C → A", r.SequenceText);
        Assert.Equal(35, r.Makespan);
    }

    [Fact]
    public void Johnson_is_optimal_for_two_machines()
    {
        double johnson = FlowShop.Johnson(TwoMachine).Makespan;

        foreach (var perm in Permutations(TwoMachine))
            Assert.True(johnson <= FlowShop.Evaluate(perm).Makespan + 1e-9);
    }

    [Fact]
    public void Evaluate_respects_machine_and_job_precedence()
    {
        var r = FlowShop.Evaluate(TwoMachine);

        foreach (var job in TwoMachine)
        {
            var m1 = r.Operations.Single(o => o.JobId == job.Id && o.Machine == 1);
            var m2 = r.Operations.Single(o => o.JobId == job.Id && o.Machine == 2);
            Assert.True(m2.Start >= m1.End);
        }
    }

    [Fact]
    public void Johnson_rejects_three_machines()
    {
        Assert.Throws<ArgumentException>(() => FlowShop.Johnson([new FlowShopJob("A", [1, 2, 3])]));
    }

    [Fact]
    public void Cds_matches_johnson_on_two_machines()
    {
        Assert.Equal(FlowShop.Johnson(TwoMachine).Makespan, FlowShop.Cds(TwoMachine).Makespan);
    }

    [Fact]
    public void Cds_on_three_machines_beats_or_matches_input_order()
    {
        FlowShopJob[] jobs =
        [
            new("J1", [6, 8, 3]),
            new("J2", [2, 4, 9]),
            new("J3", [7, 3, 5]),
            new("J4", [4, 7, 2]),
        ];

        var cds = FlowShop.Cds(jobs);

        Assert.Equal(4, cds.Sequence.Count);
        Assert.True(cds.Makespan <= FlowShop.Evaluate(jobs).Makespan);
        Assert.True(cds.Makespan >= jobs.Sum(j => j.ProcessingTimes[0])); // can't beat machine 1's total load
    }

    [Fact]
    public void Mismatched_machine_counts_are_rejected()
    {
        Assert.Throws<ArgumentException>(() =>
            FlowShop.Evaluate([new FlowShopJob("A", [1, 2]), new FlowShopJob("B", [1, 2, 3])]));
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
