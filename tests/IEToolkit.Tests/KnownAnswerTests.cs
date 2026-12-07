using IEToolkit.Verification;

namespace IEToolkit.Tests;

/// <summary>
/// Runs every entry of the shared known-answer list, the same list the website's Verification page shows.
/// </summary>
public class KnownAnswerTests
{
    public static TheoryData<string> Checks()
    {
        var data = new TheoryData<string>();
        foreach (var c in KnownAnswers.All) data.Add(c.What);
        return data;
    }

    [Theory]
    [MemberData(nameof(Checks))]
    public void Known_answer_is_reproduced(string what)
    {
        var check = KnownAnswers.All.Single(c => c.What == what);
        Assert.Equal(check.Expected, check.Compute(), check.Tolerance);
    }

    [Fact]
    public void Every_check_has_a_unique_name_and_a_source()
    {
        Assert.Equal(KnownAnswers.All.Count, KnownAnswers.All.Select(c => c.What).Distinct().Count());
        Assert.True(KnownAnswers.All.All(c => !string.IsNullOrWhiteSpace(c.Source)));
    }

    [Fact]
    public void Website_brute_force_run_finds_every_rule_optimal()
    {
        foreach (var r in BruteForce.Run(instances: 10, seed: 123))
            Assert.True(r.Matches == r.Instances, $"{r.Claim}: {r.Matches}/{r.Instances}");
    }
}
