# IE Toolkit

[![CI](https://github.com/NjeysN/ie-toolkit/actions/workflows/ci.yml/badge.svg)](https://github.com/NjeysN/ie-toolkit/actions/workflows/ci.yml)

Classic industrial engineering methods as a tested C# library, with a web app that runs entirely in the browser.

**Live demo: [njeysn.github.io/ie-toolkit](https://njeysn.github.io/ie-toolkit/)**

<!-- Screenshot: add docs/screenshot.png after the first deploy -->

## Why

Operations courses teach scheduling, line balancing, inventory and forecasting methods by hand. Free tools for them are usually spreadsheets or outdated applets. IE Toolkit puts these methods in one place, shows the result visually, and checks every algorithm against solved textbook-style examples.

## For students

Every page has a **Learn** section that explains the topic: the problem, key formulas, which method fits which goal, common mistakes, and short exercises to try in the tool. The comparison tables show how each method trades off against the others, and the conventions each method uses are written out, so results can be matched against a textbook.

## Features

| Module | Methods |
|---|---|
| **Scheduling** | Single machine: FCFS, SPT, LPT, EDD, WSPT, Moore–Hodgson. Flow shop: Johnson's rule (2 machines, optimal), CDS heuristic (m machines) |
| **Line balancing** | Cycle time from demand, Largest Candidate Rule, Ranked Positional Weight, most following tasks, and the exact optimum for up to 20 tasks. Efficiency, balance delay, smoothness index |
| **Inventory** | EOQ, EPQ, all-units quantity discounts, reorder point with safety stock (service level), newsvendor |
| **Forecasting** | Moving average, weighted moving average, exponential smoothing, Holt's method, linear trend. MAD, MSE, MAPE, bias, tracking signal, and a fair out-of-sample comparison |

Every module has:
- A chart: Gantt charts for schedules and stations, cost curves for EOQ, actual vs. forecast lines
- A comparison table that runs every method on the same data and highlights the best result
- Short explanations of what each method does and when to use it
- Light, dim and dark themes (the choice is remembered)

## Using the library

```csharp
using IEToolkit.Core.Scheduling;

Job[] jobs =
[
    new("A", ProcessingTime: 6, DueDate: 8),
    new("B", ProcessingTime: 2, DueDate: 6),
    new("C", ProcessingTime: 8, DueDate: 18),
];

var result = SingleMachine.Schedule(jobs, SingleMachineRule.EDD);
Console.WriteLine(result.SequenceText);   // B → A → C
Console.WriteLine(result.MaxLateness);    // 0

var flow = FlowShop.Johnson(
[
    new FlowShopJob("A", [5, 2]),
    new FlowShopJob("B", [3, 6]),
]);
Console.WriteLine(flow.Makespan);         // 11
```

## Project structure

```
src/IEToolkit.Core          Algorithms only: Scheduling, LineBalancing, Inventory, Forecasting (no dependencies)
src/IEToolkit.Verification  Known answers and brute-force checks, shared by the tests and the Verification page
src/IEToolkit.Web           Blazor WebAssembly app that uses Core
tests/IEToolkit.Tests       xUnit tests for the library
tests/IEToolkit.Web.Tests   bUnit component tests for the pages
tools/reference             Python script that produces independent reference values
.github/workflows      Build, test and deploy to GitHub Pages on every push
```

The algorithms are kept separate from the UI, so the same library can be used from a console app, an API or another front end.

## Testing

Correctness comes first. About 140 automated tests run on every push, and the site is only deployed if all of them pass. Each method is checked in several ways:

1. **Known answers:** hand-solved and textbook examples must be reproduced exactly
2. **Reference values:** the inverse normal function must match z-table values
3. **Brute force:** on 320 random problems, every possible solution is tried, and the rules theory calls optimal (SPT, EDD, WSPT, Moore–Hodgson, Johnson) must match the true best every time
4. **Rules that must always hold:** for example, no station exceeds the cycle time and precedence is never broken, on any input
5. **Independent implementations:** forecasts, z values and EOQ match numpy, scipy and statsmodels to within 1e-9
6. **Exact optimum:** a line balancing solver, itself checked against an exhaustive search, shows how far each heuristic is from optimal
7. **Website tests:** bUnit tests use each page like a person would and check the numbers on screen
8. **Mutation testing:** Stryker.NET plants hundreds of small bugs in the code and measures how many the tests catch. The build fails below 90%, and the score and full report are published with every deploy

See [TESTING.md](TESTING.md) for every check and where each expected value comes from, or watch them run live on the [Verification page](https://njeysn.github.io/ie-toolkit/verification).

```bash
dotnet test
```

## Running locally

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/IEToolkit.Web
```

## Tech stack

C# 14 · .NET 10 · Blazor WebAssembly · xUnit · bUnit · Stryker.NET · Python (numpy, scipy, statsmodels) for reference values · GitHub Actions · GitHub Pages

## License

MIT. Built by [Yunus Emre Özdemir](https://github.com/NjeysN), industrial engineer (MEF University, 2026).
