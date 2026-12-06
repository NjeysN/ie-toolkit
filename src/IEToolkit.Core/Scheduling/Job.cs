namespace IEToolkit.Core.Scheduling;

/// <summary>A job to be processed on a single machine.</summary>
/// <param name="Id">Job name shown in results, e.g. "A".</param>
/// <param name="ProcessingTime">Time the job needs on the machine.</param>
/// <param name="DueDate">Time by which the job should be finished.</param>
/// <param name="Weight">Importance of the job, used by WSPT. Defaults to 1.</param>
public sealed record Job(string Id, double ProcessingTime, double DueDate = 0, double Weight = 1)
{
    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(Id))
            throw new ArgumentException("Every job needs an id.");
        if (ProcessingTime < 0)
            throw new ArgumentException($"Job {Id}: processing time can't be negative.");
        if (Weight <= 0)
            throw new ArgumentException($"Job {Id}: weight must be positive.");
    }
}

/// <summary>A job placed on the timeline, with its start and completion time.</summary>
public sealed record ScheduledJob(Job Job, double Start, double Completion)
{
    /// <summary>Time the job spends in the system (all jobs are released at time 0).</summary>
    public double FlowTime => Completion;

    /// <summary>Completion minus due date. Negative means the job is early.</summary>
    public double Lateness => Completion - Job.DueDate;

    /// <summary>How late the job is; zero when it's on time.</summary>
    public double Tardiness => Math.Max(0, Lateness);

    public bool IsLate => Tardiness > 1e-9;
}
