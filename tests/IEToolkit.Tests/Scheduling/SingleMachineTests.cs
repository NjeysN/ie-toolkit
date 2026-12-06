using IEToolkit.Core.Scheduling;

namespace IEToolkit.Tests.Scheduling;

public class SingleMachineTests
{
    // Five jobs: (processing time, due date). Results below were solved by hand.
    private static readonly Job[] Jobs =
    [
        new("A", 6, 8),
        new("B", 2, 6),
        new("C", 8, 18),
        new("D", 3, 15),
        new("E", 9, 23),
    ];

    [Fact]
    public void Spt_orders_by_processing_time_and_minimizes_mean_flow_time()
    {
        var r = SingleMachine.Schedule(Jobs, SingleMachineRule.SPT);

        Assert.Equal("B → D → A → C → E", r.SequenceText);
        Assert.Equal(28, r.Makespan);
        Assert.Equal(13, r.MeanFlowTime);
        Assert.Equal(9, r.TotalTardiness);
        Assert.Equal(3, r.LateJobCount);
        Assert.Equal(5, r.MaxLateness);
    }

    [Fact]
    public void Edd_orders_by_due_date()
    {
        var r = SingleMachine.Schedule(Jobs, SingleMachineRule.EDD);

        Assert.Equal("B → A → D → C → E", r.SequenceText);
        Assert.Equal(13.6, r.MeanFlowTime, 6);
        Assert.Equal(6, r.TotalTardiness);
        Assert.Equal(2, r.LateJobCount);
        Assert.Equal(5, r.MaxLateness);
    }

    [Fact]
    public void Moore_hodgson_leaves_only_one_job_late()
    {
        var r = SingleMachine.Schedule(Jobs, SingleMachineRule.MooreHodgson);

        Assert.Equal("B → A → D → E → C", r.SequenceText);
        Assert.Equal(1, r.LateJobCount);
        Assert.True(r.Sequence.Single(j => j.IsLate).Job.Id == "C");
    }

    [Fact]
    public void Moore_hodgson_never_has_more_late_jobs_than_other_rules()
    {
        int best = SingleMachine.Schedule(Jobs, SingleMachineRule.MooreHodgson).LateJobCount;

        foreach (var rule in Enum.GetValues<SingleMachineRule>())
            Assert.True(best <= SingleMachine.Schedule(Jobs, rule).LateJobCount, $"{rule} beat Moore–Hodgson");
    }

    [Fact]
    public void Wspt_uses_processing_time_over_weight_and_keeps_input_order_on_ties()
    {
        Job[] jobs = [new("X", 3, Weight: 1), new("Y", 2, Weight: 2), new("Z", 4, Weight: 4)];

        var r = SingleMachine.Schedule(jobs, SingleMachineRule.WSPT);

        Assert.Equal("Y → Z → X", r.SequenceText);
        Assert.Equal(2 * 2 + 4 * 6 + 1 * 9, r.TotalWeightedFlowTime);
    }

    [Fact]
    public void Fcfs_keeps_input_order()
    {
        var r = SingleMachine.Schedule(Jobs, SingleMachineRule.FCFS);
        Assert.Equal("A → B → C → D → E", r.SequenceText);
    }

    [Fact]
    public void Empty_input_gives_empty_schedule()
    {
        var r = SingleMachine.Schedule([], SingleMachineRule.SPT);
        Assert.Equal(0, r.Makespan);
        Assert.Equal(0, r.MeanFlowTime);
    }

    [Fact]
    public void Negative_processing_time_is_rejected()
    {
        Assert.Throws<ArgumentException>(() =>
            SingleMachine.Schedule([new Job("A", -1, 5)], SingleMachineRule.SPT));
    }
}
