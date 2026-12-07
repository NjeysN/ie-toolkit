namespace IEToolkit.Core.LineBalancing;

/// <summary>A work element on the assembly line.</summary>
/// <param name="Id">Task name, e.g. "A".</param>
/// <param name="Time">Task time, in the same unit as the cycle time.</param>
/// <param name="Predecessors">Tasks that must be finished before this one.</param>
public sealed record WorkTask(string Id, double Time, IReadOnlyList<string> Predecessors)
{
    public WorkTask(string id, double time, params string[] predecessors)
        : this(id, time, (IReadOnlyList<string>)predecessors) { }
}

/// <summary>Rules for choosing the next task to assign to a station.</summary>
public enum BalancingRule
{
    /// <summary>Largest Candidate Rule: longest task time first.</summary>
    LargestCandidate,
    /// <summary>Ranked Positional Weight (Helgeson–Birnie): own time plus all successors' time, highest first.</summary>
    RankedPositionalWeight,
    /// <summary>Most following tasks first.</summary>
    MostFollowers
}

/// <summary>One workstation and the tasks assigned to it, in order.</summary>
public sealed record Station(int Number, IReadOnlyList<WorkTask> Tasks, double CycleTime)
{
    public double Time => Tasks.Sum(t => t.Time);
    public double IdleTime => CycleTime - Time;
}

/// <summary>A line balance and its performance measures.</summary>
/// <param name="Rule">The heuristic used, or null for the exact optimum.</param>
public sealed record BalanceResult(BalancingRule? Rule, double CycleTime, IReadOnlyList<Station> Stations)
{
    public bool IsOptimal => Rule is null;

    public double TotalWorkContent => Stations.Sum(s => s.Time);
    public int StationCount => Stations.Count;

    /// <summary>Lower bound on the number of stations: ⌈total work content / cycle time⌉.</summary>
    public int TheoreticalMinStations => (int)Math.Ceiling(TotalWorkContent / CycleTime - 1e-9);

    /// <summary>Total work content ÷ (stations × cycle time).</summary>
    public double Efficiency => StationCount == 0 ? 0 : TotalWorkContent / (StationCount * CycleTime);

    public double BalanceDelay => 1 - Efficiency;
    public double TotalIdleTime => Stations.Sum(s => s.IdleTime);

    /// <summary>√Σ(slowest station time − station time)². Zero means perfectly even stations.</summary>
    public double SmoothnessIndex
    {
        get
        {
            if (StationCount == 0) return 0;
            double max = Stations.Max(s => s.Time);
            return Math.Sqrt(Stations.Sum(s => Math.Pow(max - s.Time, 2)));
        }
    }
}

/// <summary>Single-model assembly line balancing heuristics.</summary>
public static class LineBalancer
{
    /// <summary>Cycle time needed to meet demand: available production time ÷ demand.</summary>
    public static double CycleTime(double availableTime, double demand)
    {
        if (availableTime <= 0 || demand <= 0)
            throw new ArgumentException("Available time and demand must be positive.");
        return availableTime / demand;
    }

    /// <summary>
    /// Opens stations one at a time. Each station takes the best-ranked task whose predecessors are
    /// all assigned and that still fits in the remaining time, until nothing fits. Ties keep input order.
    /// </summary>
    public static BalanceResult Balance(IEnumerable<WorkTask> tasks, double cycleTime, BalancingRule rule)
    {
        var list = tasks.ToList();
        Validate(list, cycleTime);

        var successors = AllSuccessors(list);
        var byId = list.ToDictionary(t => t.Id);
        Func<WorkTask, double> priority = rule switch
        {
            BalancingRule.LargestCandidate => t => t.Time,
            BalancingRule.RankedPositionalWeight => t => t.Time + successors[t.Id].Sum(s => byId[s].Time),
            BalancingRule.MostFollowers => t => successors[t.Id].Count,
            _ => throw new ArgumentOutOfRangeException(nameof(rule))
        };
        var ranked = list.OrderByDescending(priority).ToList(); // stable: ties keep input order

        var assigned = new HashSet<string>();
        var stations = new List<Station>();
        while (assigned.Count < list.Count)
        {
            var current = new List<WorkTask>();
            double remaining = cycleTime;
            while (true)
            {
                var next = ranked.FirstOrDefault(t =>
                    !assigned.Contains(t.Id) &&
                    t.Predecessors.All(assigned.Contains) &&
                    t.Time <= remaining + 1e-9);
                if (next is null) break;
                current.Add(next);
                assigned.Add(next.Id);
                remaining -= next.Time;
            }
            stations.Add(new Station(stations.Count + 1, current, cycleTime));
        }

        return new BalanceResult(rule, cycleTime, stations);
    }

    /// <summary>Largest number of tasks <see cref="BalanceOptimal"/> accepts.</summary>
    public const int MaxExactTasks = 20;

    /// <summary>
    /// The true minimum number of stations, by dynamic programming over every set of tasks that can be
    /// finished first (sets closed under precedence). For each set only the best way to reach it is kept:
    /// fewest stations, then the least time in the open station. A state that is no worse on both counts
    /// can always finish at least as well, so nothing better is thrown away and the result is optimal.
    /// </summary>
    public static BalanceResult BalanceOptimal(IEnumerable<WorkTask> tasks, double cycleTime)
    {
        var list = tasks.ToList();
        Validate(list, cycleTime);
        int n = list.Count;
        if (n > MaxExactTasks)
            throw new ArgumentException($"The exact solver handles up to {MaxExactTasks} tasks. Use a heuristic for larger lines.");
        if (n == 0) return new BalanceResult(null, cycleTime, []);

        var index = list.Select((t, i) => (t.Id, i)).ToDictionary(x => x.Id, x => x.i);
        var needs = list.Select(t => t.Predecessors.Aggregate(0, (mask, p) => mask | 1 << index[p])).ToArray();

        var best = new Dictionary<int, State> { [0] = new State(1, 0, -1, -1) };
        var layer = new List<int> { 0 };
        for (int size = 0; size < n; size++)
        {
            var next = new HashSet<int>();
            foreach (int mask in layer)
            {
                var from = best[mask];
                for (int i = 0; i < n; i++)
                {
                    if ((mask & 1 << i) != 0 || (needs[i] & ~mask) != 0) continue;
                    double time = list[i].Time;
                    var candidate = from.Load + time <= cycleTime + 1e-9
                        ? new State(from.Stations, from.Load + time, mask, i)
                        : new State(from.Stations + 1, time, mask, i);
                    int added = mask | 1 << i;
                    if (!best.TryGetValue(added, out var current) || candidate.IsBetterThan(current))
                        best[added] = candidate;
                    next.Add(added);
                }
            }
            layer = [.. next];
        }

        // Walk back from the full set to recover which station each task went to.
        var placed = new List<(int Task, int Station)>();
        for (int mask = (1 << n) - 1; mask != 0; mask = best[mask].Parent)
            placed.Add((best[mask].Task, best[mask].Stations));
        placed.Reverse();

        var stations = placed.GroupBy(p => p.Station).OrderBy(g => g.Key)
            .Select(g => new Station(g.Key, g.Select(p => list[p.Task]).ToList(), cycleTime))
            .ToList();
        return new BalanceResult(null, cycleTime, stations);
    }

    private readonly record struct State(int Stations, double Load, int Parent, int Task)
    {
        public bool IsBetterThan(State other) =>
            Stations < other.Stations || (Stations == other.Stations && Load < other.Load - 1e-12);
    }

    /// <summary>Positional weight of each task: own time plus the time of every task that follows it.</summary>
    public static IReadOnlyDictionary<string, double> PositionalWeights(IEnumerable<WorkTask> tasks)
    {
        var list = tasks.ToList();
        var byId = list.ToDictionary(t => t.Id);
        var successors = AllSuccessors(list);
        return list.ToDictionary(t => t.Id, t => t.Time + successors[t.Id].Sum(s => byId[s].Time));
    }

    // Every task that directly or indirectly follows each task.
    private static Dictionary<string, HashSet<string>> AllSuccessors(List<WorkTask> tasks)
    {
        var direct = tasks.ToDictionary(t => t.Id, _ => new List<string>());
        foreach (var t in tasks)
            foreach (var p in t.Predecessors)
                direct[p].Add(t.Id);

        var result = new Dictionary<string, HashSet<string>>();
        HashSet<string> Visit(string id)
        {
            if (result.TryGetValue(id, out var done)) return done;
            var set = new HashSet<string>();
            foreach (var s in direct[id])
            {
                set.Add(s);
                set.UnionWith(Visit(s));
            }
            return result[id] = set;
        }
        foreach (var t in tasks) Visit(t.Id);
        return result;
    }

    private static void Validate(List<WorkTask> tasks, double cycleTime)
    {
        if (cycleTime <= 0) throw new ArgumentException("Cycle time must be positive.");

        var ids = new HashSet<string>();
        foreach (var t in tasks)
        {
            if (string.IsNullOrWhiteSpace(t.Id)) throw new ArgumentException("Every task needs an id.");
            if (!ids.Add(t.Id)) throw new ArgumentException($"Task id {t.Id} is used twice.");
            if (t.Time < 0) throw new ArgumentException($"Task {t.Id}: time can't be negative.");
            if (t.Time > cycleTime + 1e-9)
                throw new ArgumentException($"Task {t.Id} takes {t.Time}, longer than the cycle time ({cycleTime}). Raise the cycle time or split the task.");
        }
        foreach (var t in tasks)
            foreach (var p in t.Predecessors)
                if (!ids.Contains(p)) throw new ArgumentException($"Task {t.Id}: predecessor {p} doesn't exist.");

        // Kahn's algorithm: if we can't order every task, the precedence graph has a cycle.
        var indegree = tasks.ToDictionary(t => t.Id, t => t.Predecessors.Distinct().Count());
        var queue = new Queue<string>(indegree.Where(kv => kv.Value == 0).Select(kv => kv.Key));
        int seen = 0;
        while (queue.Count > 0)
        {
            var id = queue.Dequeue();
            seen++;
            foreach (var t in tasks.Where(t => t.Predecessors.Contains(id)))
                if (--indegree[t.Id] == 0) queue.Enqueue(t.Id);
        }
        if (seen != tasks.Count) throw new ArgumentException("The precedence relations contain a loop.");
    }
}
