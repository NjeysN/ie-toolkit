namespace IEToolkit.Core.Scheduling;

/// <summary>Dispatching rules for sequencing jobs on one machine.</summary>
public enum SingleMachineRule
{
    /// <summary>First come, first served: keep the input order.</summary>
    FCFS,
    /// <summary>Shortest processing time first. Minimizes mean flow time.</summary>
    SPT,
    /// <summary>Longest processing time first.</summary>
    LPT,
    /// <summary>Earliest due date first. Minimizes maximum lateness.</summary>
    EDD,
    /// <summary>Weighted shortest processing time (smallest p/w first). Minimizes total weighted flow time.</summary>
    WSPT,
    /// <summary>Moore–Hodgson algorithm. Minimizes the number of late jobs.</summary>
    MooreHodgson
}

/// <summary>Single-machine scheduling. All jobs are available at time 0.</summary>
public static class SingleMachine
{
    public static ScheduleResult Schedule(IEnumerable<Job> jobs, SingleMachineRule rule)
    {
        ArgumentNullException.ThrowIfNull(jobs);
        var list = jobs.ToList();
        list.ForEach(j => j.Validate());

        // OrderBy is stable, so ties keep the input order.
        IEnumerable<Job> order = rule switch
        {
            SingleMachineRule.FCFS => list,
            SingleMachineRule.SPT => list.OrderBy(j => j.ProcessingTime),
            SingleMachineRule.LPT => list.OrderByDescending(j => j.ProcessingTime),
            SingleMachineRule.EDD => list.OrderBy(j => j.DueDate),
            SingleMachineRule.WSPT => list.OrderBy(j => j.ProcessingTime / j.Weight),
            SingleMachineRule.MooreHodgson => MooreHodgsonOrder(list),
            _ => throw new ArgumentOutOfRangeException(nameof(rule))
        };

        return new ScheduleResult(rule, Timeline(order));
    }

    /// <summary>Places jobs back to back in the given order, starting at time 0.</summary>
    public static IReadOnlyList<ScheduledJob> Timeline(IEnumerable<Job> order)
    {
        var result = new List<ScheduledJob>();
        double t = 0;
        foreach (var job in order)
        {
            result.Add(new ScheduledJob(job, t, t + job.ProcessingTime));
            t += job.ProcessingTime;
        }
        return result;
    }

    // Go through jobs in EDD order. Whenever the current job would finish late,
    // drop the longest job scheduled so far and move it to the end.
    private static List<Job> MooreHodgsonOrder(List<Job> jobs)
    {
        var onTime = new List<Job>();
        var late = new List<Job>();
        double t = 0;

        foreach (var job in jobs.OrderBy(j => j.DueDate))
        {
            onTime.Add(job);
            t += job.ProcessingTime;
            if (t > job.DueDate + 1e-9)
            {
                var longest = onTime.MaxBy(j => j.ProcessingTime)!;
                onTime.Remove(longest);
                late.Add(longest);
                t -= longest.ProcessingTime;
            }
        }

        return [.. onTime, .. late.OrderBy(j => j.DueDate)];
    }
}
