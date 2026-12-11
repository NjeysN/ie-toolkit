using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace IEToolkit.Api.Tests;

/// <summary>Starts the API in memory and calls it over HTTP, exactly as the assistant will.</summary>
public class ApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client = factory.CreateClient();

    private static readonly object FiveJobs = new[]
    {
        new { id = "A", processingTime = 6, dueDate = 8 }, new { id = "B", processingTime = 2, dueDate = 6 },
        new { id = "C", processingTime = 8, dueDate = 18 }, new { id = "D", processingTime = 3, dueDate = 15 },
        new { id = "E", processingTime = 9, dueDate = 23 },
    };

    private async Task<JsonElement> Post(string path, object body, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var response = await client.PostAsJsonAsync(path, body);
        Assert.Equal(expected, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static string Order(JsonElement r) =>
        string.Join(" ", r.GetProperty("sequence").EnumerateArray().Select(s => s.ValueKind == JsonValueKind.String ? s.GetString() : s.GetProperty("id").GetString()));

    [Fact]
    public async Task Health_check_answers()
    {
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
    }

    [Theory]
    [InlineData("SPT", "B D A C E")]
    [InlineData("EDD", "B A D C E")]
    [InlineData("MooreHodgson", "B A D E C")]
    public async Task Single_machine_rules_match_the_library(string rule, string order)
    {
        var r = await Post("/api/v1/scheduling/single-machine", new { jobs = FiveJobs, rule });
        Assert.Equal(order, Order(r));
        Assert.Equal(rule, r.GetProperty("rule").GetString());
    }

    [Fact]
    public async Task Single_machine_returns_metrics()
    {
        var m = (await Post("/api/v1/scheduling/single-machine", new { jobs = FiveJobs, rule = "SPT" })).GetProperty("metrics");

        Assert.Equal(28, m.GetProperty("makespan").GetDouble());
        Assert.Equal(13, m.GetProperty("meanFlowTime").GetDouble());
        Assert.Equal(3, m.GetProperty("lateJobs").GetInt32());
    }

    [Fact]
    public async Task Flow_shop_auto_uses_johnson_for_two_machines()
    {
        var jobs = new[] { new { id = "A", times = new[] { 5, 2 } }, new { id = "B", times = new[] { 3, 6 } },
                           new { id = "C", times = new[] { 8, 4 } }, new { id = "D", times = new[] { 10, 7 } },
                           new { id = "E", times = new[] { 7, 12 } } };
        var r = await Post("/api/v1/scheduling/flow-shop", new { jobs });

        Assert.Equal("B E D C A", Order(r));
        Assert.Equal(35, r.GetProperty("makespan").GetDouble());
        Assert.True(r.GetProperty("optimal").GetBoolean());
        Assert.Equal(45, r.GetProperty("inputOrderMakespan").GetDouble());
    }

    [Fact]
    public async Task Flow_shop_auto_uses_cds_for_three_machines()
    {
        var jobs = new[] { new { id = "J1", times = new[] { 3, 9, 4 } }, new { id = "J2", times = new[] { 3, 1, 5 } },
                           new { id = "J3", times = new[] { 7, 1, 6 } }, new { id = "J4", times = new[] { 9, 5, 8 } },
                           new { id = "J5", times = new[] { 2, 9, 3 } } };
        var r = await Post("/api/v1/scheduling/flow-shop", new { jobs });

        Assert.Equal(42, r.GetProperty("makespan").GetDouble());
        Assert.False(r.GetProperty("optimal").GetBoolean());
    }

    [Fact]
    public async Task Invalid_input_gets_a_400_with_the_reason()
    {
        var r = await Post("/api/v1/scheduling/single-machine",
            new { jobs = new[] { new { id = "A", processingTime = -1, dueDate = 5 } }, rule = "SPT" }, HttpStatusCode.BadRequest);
        Assert.Contains("negative", r.GetProperty("error").GetString());

        r = await Post("/api/v1/scheduling/single-machine", new { jobs = FiveJobs, rule = "Banana" }, HttpStatusCode.BadRequest);
        Assert.Contains("rule", r.GetProperty("error").GetString());

        r = await Post("/api/v1/scheduling/single-machine", new { jobs = Array.Empty<object>(), rule = "SPT" }, HttpStatusCode.BadRequest);
        Assert.Contains("at least one job", r.GetProperty("error").GetString());
    }
}
