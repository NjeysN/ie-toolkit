using System.Globalization;
using System.Net;
using IEToolkit.Web.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace IEToolkit.Web.Tests;

/// <summary>
/// Component tests: each page is rendered, used like a person would (clicking, typing, choosing),
/// and the numbers on screen are checked. These test the web layer on top of the library tests.
/// </summary>
public class PageTests : TestContext
{
    public PageTests()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        // The Verification page asks for mutation.json; answer "not found", as when running locally.
        Services.AddSingleton(new HttpClient(new NotFoundHandler()) { BaseAddress = new Uri("http://localhost/") });
    }

    [Fact]
    public void Scheduling_shows_the_edd_result_by_default()
    {
        var page = RenderComponent<Scheduling>();
        Assert.Equal("B → A → D → C → E", page.Find(".sequence").TextContent);
    }

    [Fact]
    public void Choosing_another_rule_updates_the_result()
    {
        var page = RenderComponent<Scheduling>();
        page.Find("select").Change("SPT");

        Assert.Equal("B → D → A → C → E", page.Find(".sequence").TextContent);
        Assert.Contains("13", page.FindAll(".metric-value")[1].TextContent);   // mean flow time
    }

    [Fact]
    public void Flow_shop_tab_runs_johnsons_rule()
    {
        var page = RenderComponent<Scheduling>();
        page.FindAll(".tab")[1].Click();

        Assert.Equal("B → E → D → C → A", page.Find(".sequence").TextContent);
        Assert.Equal("35", page.Find(".metric-value").TextContent);
    }

    [Fact]
    public void Adding_a_job_recalculates()
    {
        var page = RenderComponent<Scheduling>();
        page.FindAll("button").First(b => b.TextContent == "Add job").Click();

        Assert.Equal(6, page.FindAll(".input-table tbody tr").Count);
        Assert.Contains("F", page.Find(".sequence").TextContent);
    }

    [Fact]
    public void Line_balancing_shows_the_exact_optimum()
    {
        var page = RenderComponent<LineBalancing>();
        Assert.Contains("Exact optimum: 3 stations", page.Markup.Replace("<strong>", "").Replace("</strong>", ""));
    }

    [Fact]
    public void Line_balancing_reports_a_task_longer_than_the_cycle_time()
    {
        var page = RenderComponent<LineBalancing>();
        page.FindAll("input[type=number]").Last().Change("4");   // the cycle time field

        Assert.Contains("longer than the cycle time", page.Find(".error").TextContent);
    }

    [Fact]
    public void Inventory_shows_the_textbook_eoq()
    {
        var page = RenderComponent<Inventory>();
        Assert.Equal("700", page.Find(".metric-value").TextContent);   // √(2 · 5000 · 49 / 1)
    }

    [Fact]
    public void Forecasting_reads_turkish_decimals()
    {
        var page = RenderComponent<Forecasting>();
        page.Find("textarea").Change("10,5 11 12,5 13 14,5");

        Assert.Empty(page.FindAll(".error"));
        Assert.Contains("10.5", page.Markup);
    }

    [Fact]
    public void Forecasting_rejects_ambiguous_numbers_with_a_message()
    {
        var page = RenderComponent<Forecasting>();
        page.Find("textarea").Change("1,2,3 4 5");

        Assert.Contains("ambiguous", page.Find(".error").TextContent);
    }

    [Fact]
    public void Verification_page_passes_every_known_answer()
    {
        var page = RenderComponent<IEToolkit.Web.Pages.Verification>();
        var tag = page.Find(".panel .tag").TextContent;
        var parts = tag.Split(' ');

        Assert.Equal(parts[0], parts[2]);   // "25 / 25 passed"
        Assert.Empty(page.FindAll("td.fail"));
    }

    private sealed class NotFoundHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
