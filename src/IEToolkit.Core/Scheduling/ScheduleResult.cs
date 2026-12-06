namespace IEToolkit.Core.Scheduling;

/// <summary>A single-machine sequence and its performance measures.</summary>
public sealed class ScheduleResult
{
    public ScheduleResult(SingleMachineRule rule, IReadOnlyList<ScheduledJob> sequence)
    {
        Rule = rule;
        Sequence = sequence;
    }

    public SingleMachineRule Rule { get; }
    public IReadOnlyList<ScheduledJob> Sequence { get; }

    public double Makespan => Sequence.Count == 0 ? 0 : Sequence[^1].Completion;
    public double TotalFlowTime => Sequence.Sum(j => j.FlowTime);
    public double MeanFlowTime => Sequence.Count == 0 ? 0 : TotalFlowTime / Sequence.Count;
    public double TotalWeightedFlowTime => Sequence.Sum(j => j.Job.Weight * j.FlowTime);
    public double TotalTardiness => Sequence.Sum(j => j.Tardiness);
    public double MeanTardiness => Sequence.Count == 0 ? 0 : TotalTardiness / Sequence.Count;
    public double MaxLateness => Sequence.Count == 0 ? 0 : Sequence.Max(j => j.Lateness);
    public double MaxTardiness => Sequence.Count == 0 ? 0 : Sequence.Max(j => j.Tardiness);
    public int LateJobCount => Sequence.Count(j => j.IsLate);

    /// <summary>Average number of jobs in the system: total flow time / makespan.</summary>
    public double AverageJobsInSystem => Makespan == 0 ? 0 : TotalFlowTime / Makespan;

    /// <summary>Job ids in processing order, e.g. "B → D → A".</summary>
    public string SequenceText => string.Join(" → ", Sequence.Select(j => j.Job.Id));
}
