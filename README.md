# IE Toolkit

[![CI](https://github.com/NjeysN/ie-toolkit/actions/workflows/ci.yml/badge.svg)](https://github.com/NjeysN/ie-toolkit/actions/workflows/ci.yml)

Classic industrial engineering methods as a tested C# library, with a web app that runs entirely in the browser.

**Live demo: [njeysn.github.io/ie-toolkit](https://njeysn.github.io/ie-toolkit/)**

<!-- Screenshot: add docs/screenshot.png after the first deploy -->

## Why

Operations courses teach scheduling, line balancing, inventory and forecasting methods by hand. Free tools for them are usually spreadsheets or outdated applets. IE Toolkit puts these methods in one place, shows the result visually, and checks every algorithm against solved textbook-style examples.

## Features

| Module | Methods |
|---|---|
| **Scheduling** | Single machine: FCFS, SPT, LPT, EDD, WSPT, Moore–Hodgson. Flow shop: Johnson's rule (2 machines, optimal), CDS heuristic (m machines) |
| **Line balancing** | Cycle time from demand, Largest Candidate Rule, Ranked Positional Weight, most following tasks. Efficiency, balance delay, smoothness index |
| **Inventory** | EOQ, EPQ, all-units quantity discounts, reorder point with safety stock (service level), newsvendor |
| **Forecasting** | Moving average, weighted moving average, exponential smoothing, Holt's method, linear trend. MAD, MSE, MAPE, bias, tracking signal |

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
src/IEToolkit.Core     Algorithms only: Scheduling, LineBalancing, Inventory, Forecasting (no dependencies)
src/IEToolkit.Web      Blazor WebAssembly app that uses Core
tests/IEToolkit.Tests  xUnit tests checked against hand-solved examples
.github/workflows      Build, test and deploy to GitHub Pages on every push
```

The algorithms are kept separate from the UI, so the same library can be used from a console app, an API or another front end.

## Testing

40 tests check every algorithm against hand-solved, textbook-style examples. Some go further:
- Johnson's rule is compared with every possible job order (brute force) to confirm it's optimal
- Every line balance is checked for cycle time and precedence violations
- The inverse normal function is checked against z-table values

```bash
dotnet test
```

## Running locally

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/IEToolkit.Web
```

## Tech stack

C# 14 · .NET 10 · Blazor WebAssembly · xUnit · GitHub Actions · GitHub Pages

## License

MIT. Built by [Yunus Emre Özdemir](https://github.com/NjeysN), industrial engineer (MEF University, 2026).
