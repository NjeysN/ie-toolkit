using System.Text.Json.Serialization;
using IEToolkit.Api;
using IEToolkit.Core.Scheduling;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.Configure<Microsoft.AspNetCore.Routing.RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);

var app = builder.Build();

// Invalid input becomes a 400 with the library's message ("Job A: processing time can't be negative."),
// never a 500 and never a guessed answer.
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (Exception ex) when (ex is ArgumentException or BadHttpRequestException or System.Text.Json.JsonException)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        var message = ex is ArgumentException
            ? ex.Message
            : "The request body doesn't match this endpoint: " + (ex.InnerException?.Message ?? ex.Message);
        await context.Response.WriteAsJsonAsync(new ErrorResponse(message));
    }
});

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

var api = app.MapGroup("/api/v1/scheduling");

api.MapPost("/single-machine", (SingleMachineRequest request) =>
{
    if (request.Jobs is null || request.Jobs.Count == 0)
        throw new ArgumentException("Send at least one job.");
    if (request.Jobs.Count > 50)
        throw new ArgumentException("Send at most 50 jobs.");

    var jobs = request.Jobs.Select(j => new Job(j.Id, j.ProcessingTime, j.DueDate, j.Weight));
    return Results.Ok(SingleMachine.Schedule(jobs, request.Rule).ToResponse());
});

api.MapPost("/flow-shop", (FlowShopRequest request) =>
{
    if (request.Jobs is null || request.Jobs.Count == 0)
        throw new ArgumentException("Send at least one job.");
    if (request.Jobs.Count > 50)
        throw new ArgumentException("Send at most 50 jobs.");

    var jobs = request.Jobs.Select(j => new FlowShopJob(j.Id, j.Times)).ToList();
    int machines = jobs[0].MachineCount;
    var method = request.Method == FlowShopMethod.Auto
        ? (machines == 2 ? FlowShopMethod.Johnson : FlowShopMethod.Cds)
        : request.Method;

    var result = method == FlowShopMethod.Johnson ? FlowShop.Johnson(jobs) : FlowShop.Cds(jobs);
    var inputOrder = FlowShop.Evaluate(jobs);

    return Results.Ok(new FlowShopResponse(
        result.Method,
        Optimal: method == FlowShopMethod.Johnson,
        result.Sequence.Select(j => j.Id).ToList(),
        result.Makespan,
        inputOrder.Makespan,
        result.Operations.Select(o => new OperationDto(o.JobId, o.Machine, o.Start, o.End)).ToList()));
});

app.Run();

/// <summary>Lets integration tests start the app in memory.</summary>
public partial class Program;
