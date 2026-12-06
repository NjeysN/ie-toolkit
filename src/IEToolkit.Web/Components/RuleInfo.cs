using IEToolkit.Core.Scheduling;

namespace IEToolkit.Web.Components;

/// <summary>Display names and one-line explanations for the scheduling rules.</summary>
public static class RuleInfo
{
    public static string Name(SingleMachineRule rule) => rule switch
    {
        SingleMachineRule.FCFS => "FCFS (first come, first served)",
        SingleMachineRule.SPT => "SPT (shortest processing time)",
        SingleMachineRule.LPT => "LPT (longest processing time)",
        SingleMachineRule.EDD => "EDD (earliest due date)",
        SingleMachineRule.WSPT => "WSPT (weighted shortest processing time)",
        SingleMachineRule.MooreHodgson => "Moore–Hodgson",
        _ => rule.ToString()
    };

    public static string ShortName(SingleMachineRule rule) =>
        rule == SingleMachineRule.MooreHodgson ? "Moore–Hodgson" : rule.ToString();

    public static string Explain(SingleMachineRule rule) => rule switch
    {
        SingleMachineRule.FCFS => "Processes jobs in the order they arrived. Simple and fair, but optimizes nothing.",
        SingleMachineRule.SPT => "Shortest jobs first. Minimizes mean flow time and the average number of jobs waiting.",
        SingleMachineRule.LPT => "Longest jobs first. Rarely good on one machine; shown for comparison.",
        SingleMachineRule.EDD => "Earliest due date first. Minimizes the maximum lateness.",
        SingleMachineRule.WSPT => "Smallest processing time ÷ weight first. Minimizes total weighted flow time.",
        SingleMachineRule.MooreHodgson => "Starts from EDD and pushes the longest job to the end whenever one would be late. Minimizes the number of late jobs.",
        _ => ""
    };

    public static string Format(double value) => value.ToString("0.##");
}
