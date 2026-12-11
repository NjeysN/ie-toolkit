using IEToolkit.Core.Scheduling;

namespace IEToolkit.Api;

// Requests and responses are plain records so the JSON shape is easy to read and to call from any language.

public sealed record SingleMachineJobDto(string Id, double ProcessingTime, double DueDate = 0, double Weight = 1);

public sealed record SingleMachineRequest(IReadOnlyList<SingleMachineJobDto> Jobs, SingleMachineRule Rule);

public sealed record ScheduledJobDto(string Id, double Start, double Completion, double Lateness, double Tardiness, bool Late);

public sealed record SingleMachineMetrics(
    double Makespan, double MeanFlowTime, double TotalWeightedFlowTime, double TotalTardiness,
    double MeanTardiness, double MaxLateness, int LateJobs);

public sealed record SingleMachineResponse(SingleMachineRule Rule, IReadOnlyList<ScheduledJobDto> Sequence, SingleMachineMetrics Metrics);

public sealed record FlowShopJobDto(string Id, IReadOnlyList<double> Times);

public enum FlowShopMethod
{
    /// <summary>Johnson's rule for 2 machines (optimal), CDS for 3 or more.</summary>
    Auto,
    Johnson,
    Cds
}

public sealed record FlowShopRequest(IReadOnlyList<FlowShopJobDto> Jobs, FlowShopMethod Method = FlowShopMethod.Auto);

public sealed record OperationDto(string JobId, int Machine, double Start, double End);

public sealed record FlowShopResponse(
    string Method, bool Optimal, IReadOnlyList<string> Sequence, double Makespan,
    double InputOrderMakespan, IReadOnlyList<OperationDto> Operations);

public sealed record ErrorResponse(string Error);

public static class Mapping
{
    public static SingleMachineResponse ToResponse(this ScheduleResult r) => new(
        r.Rule,
        r.Sequence.Select(s => new ScheduledJobDto(s.Job.Id, s.Start, s.Completion, s.Lateness, s.Tardiness, s.IsLate)).ToList(),
        new SingleMachineMetrics(r.Makespan, r.MeanFlowTime, r.TotalWeightedFlowTime, r.TotalTardiness,
            r.MeanTardiness, r.MaxLateness, r.LateJobCount));
}
