namespace IEToolkit.Core.Scheduling;

/// <summary>A job that visits every machine in the same order (machine 1, 2, ..., m).</summary>
/// <param name="Id">Job name, e.g. "A".</param>
/// <param name="ProcessingTimes">Time on each machine, in machine order.</param>
public sealed record FlowShopJob(string Id, IReadOnlyList<double> ProcessingTimes)
{
    public int MachineCount => ProcessingTimes.Count;
}

/// <summary>One job's time slot on one machine.</summary>
public sealed record Operation(string JobId, int Machine, double Start, double End);

/// <summary>A flow shop sequence, its timeline and makespan.</summary>
public sealed record FlowShopResult(
    string Method,
    IReadOnlyList<FlowShopJob> Sequence,
    IReadOnlyList<Operation> Operations,
    double Makespan)
{
    public int MachineCount => Sequence.Count == 0 ? 0 : Sequence[0].MachineCount;
    public string SequenceText => string.Join(" → ", Sequence.Select(j => j.Id));

    /// <summary>Idle time on a machine (1-based) between time 0 and the makespan.</summary>
    public double IdleTime(int machine) =>
        Makespan - Operations.Where(o => o.Machine == machine).Sum(o => o.End - o.Start);
}

/// <summary>Permutation flow shop scheduling: Johnson's rule and the CDS heuristic.</summary>
public static class FlowShop
{
    /// <summary>
    /// Johnson's rule for 2 machines. Gives the minimum makespan.
    /// Jobs with p1 &lt; p2 go first in increasing p1; the rest go last in decreasing p2.
    /// </summary>
    public static FlowShopResult Johnson(IEnumerable<FlowShopJob> jobs)
    {
        var list = Validated(jobs);
        if (list.Count > 0 && list[0].MachineCount != 2)
            throw new ArgumentException("Johnson's rule needs exactly 2 machines. Use CDS for more.");

        return Evaluate(JohnsonOrder(list, j => j.ProcessingTimes[0], j => j.ProcessingTimes[1]), "Johnson's rule");
    }

    /// <summary>
    /// Campbell–Dudek–Smith heuristic for m machines. Builds m−1 two-machine problems
    /// (sum of the first k machines vs. sum of the last k), solves each with Johnson's rule
    /// and keeps the sequence with the lowest makespan.
    /// </summary>
    public static FlowShopResult Cds(IEnumerable<FlowShopJob> jobs)
    {
        var list = Validated(jobs);
        if (list.Count == 0) return Evaluate(list, "CDS");

        int m = list[0].MachineCount;
        if (m < 2) throw new ArgumentException("CDS needs at least 2 machines.");

        FlowShopResult? best = null;
        for (int k = 1; k < m; k++)
        {
            int kk = k;
            var order = JohnsonOrder(list,
                j => j.ProcessingTimes.Take(kk).Sum(),
                j => j.ProcessingTimes.Skip(m - kk).Sum());
            var candidate = Evaluate(order, $"CDS (best of {m - 1} sub-problems, k = {k})");
            if (best is null || candidate.Makespan < best.Makespan - 1e-9)
                best = candidate;
        }
        return best!;
    }

    /// <summary>Builds the timeline for a given sequence. Each job starts on a machine when both
    /// the machine is free and the job has left the previous machine.</summary>
    public static FlowShopResult Evaluate(IEnumerable<FlowShopJob> sequence, string method = "Given order")
    {
        var list = Validated(sequence);
        var ops = new List<Operation>();
        if (list.Count == 0) return new FlowShopResult(method, list, ops, 0);

        int m = list[0].MachineCount;
        var machineFree = new double[m];

        foreach (var job in list)
        {
            double prevEnd = 0;
            for (int i = 0; i < m; i++)
            {
                double start = Math.Max(machineFree[i], prevEnd);
                double end = start + job.ProcessingTimes[i];
                ops.Add(new Operation(job.Id, i + 1, start, end));
                machineFree[i] = end;
                prevEnd = end;
            }
        }

        return new FlowShopResult(method, list, ops, machineFree[m - 1]);
    }

    private static List<FlowShopJob> JohnsonOrder(
        List<FlowShopJob> jobs, Func<FlowShopJob, double> p1, Func<FlowShopJob, double> p2)
    {
        var first = jobs.Where(j => p1(j) < p2(j)).OrderBy(p1);
        var last = jobs.Where(j => p1(j) >= p2(j)).OrderByDescending(p2);
        return [.. first, .. last];
    }

    private static List<FlowShopJob> Validated(IEnumerable<FlowShopJob> jobs)
    {
        ArgumentNullException.ThrowIfNull(jobs);
        var list = jobs.ToList();
        if (list.Count == 0) return list;

        int m = list[0].MachineCount;
        foreach (var j in list)
        {
            if (string.IsNullOrWhiteSpace(j.Id))
                throw new ArgumentException("Every job needs an id.");
            if (j.MachineCount != m)
                throw new ArgumentException($"Job {j.Id} has {j.MachineCount} times but other jobs have {m}.");
            if (j.ProcessingTimes.Any(p => p < 0))
                throw new ArgumentException($"Job {j.Id}: processing times can't be negative.");
        }
        return list;
    }
}
