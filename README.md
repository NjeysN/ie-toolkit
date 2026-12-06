# IE Toolkit

[![CI](https://github.com/NjeysN/ie-toolkit/actions/workflows/ci.yml/badge.svg)](https://github.com/NjeysN/ie-toolkit/actions/workflows/ci.yml)

Classic industrial engineering methods as a tested C# library, with a web app that runs entirely in the browser.

**Live demo: [njeysn.github.io/ie-toolkit](https://njeysn.github.io/ie-toolkit/)**

<!-- Screenshot: add docs/screenshot.png after the first deploy -->

## Why

Operations courses teach scheduling, line balancing, inventory and forecasting methods by hand. Free tools for them are usually spreadsheets or outdated applets. IE Toolkit puts these methods in one place, shows the result visually, and checks every algorithm against solved textbook-style examples.

## Features

### Scheduling (available)

| Problem | Methods | Optimizes |
|---|---|---|
| Single machine | FCFS, SPT, LPT, EDD, WSPT, Moore–Hodgson | Mean flow time, max lateness, weighted flow time, number of late jobs |
| 2-machine flow shop | Johnson's rule | Makespan (optimal) |
| m-machine flow shop | Campbell–Dudek–Smith (CDS) heuristic | Makespan |

- Gantt chart for every result, with late jobs highlighted
- A comparison table that runs every rule on the same jobs and highlights the best value for each measure
- Metrics: makespan, mean flow time, tardiness, lateness, late jobs, average jobs in system, idle time per machine

### Planned

Line balancing, inventory models and forecasting. See [ROADMAP.md](ROADMAP.md).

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
src/IEToolkit.Core     Algorithms only: no UI, no dependencies
src/IEToolkit.Web      Blazor WebAssembly app that uses Core
tests/IEToolkit.Tests  xUnit tests checked against hand-solved examples
.github/workflows      Build, test and deploy to GitHub Pages on every push
```

The algorithms are kept separate from the UI, so the same library can be used from a console app, an API or another front end.

## Testing

Every algorithm is tested against hand-solved examples. Johnson's rule is also checked against every possible sequence (brute force) to confirm it's optimal.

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
