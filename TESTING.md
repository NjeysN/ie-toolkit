# How IE Toolkit is tested

A tool that gives wrong answers is worse than no tool. Every method is checked in several ways, and all checks run automatically on every push through [GitHub Actions](https://github.com/NjeysN/ie-toolkit/actions/workflows/ci.yml). If any check fails, the site is not deployed.

You can also see the checks run live in your browser on the **[Verification page](https://njeysn.github.io/ie-toolkit/verification)**.

## 1. Known answers (hand-solved examples)

Each module has small problems solved by hand, step by step, before the code was written. The tests check the exact sequence, station layout or value, not just "close enough".

The known answers live in **one shared list** ([`src/IEToolkit.Verification/KnownAnswers.cs`](src/IEToolkit.Verification/KnownAnswers.cs)). The test project runs every entry, and the website's Verification page runs the same entries, so the page can never show ✓ for something the tests don't check.

| Module | Example | Expected |
|---|---|---|
| Scheduling | 5 jobs, SPT | Order B → D → A → C → E, mean flow time 13, total tardiness 9 |
| Scheduling | Same jobs, EDD | Max lateness 5, 2 late jobs |
| Scheduling | Same jobs, Moore–Hodgson | Only job C late |
| Scheduling | 5 jobs, 2 machines, Johnson's rule | Order B → E → D → C → A, makespan 35 |
| Line balancing | 8 tasks, cycle time 10 | LCR: A C F \| E B \| D G H, efficiency 93.3%, smoothness √2 |
| Line balancing | Same tasks | Positional weights A = 28, C = 17, F = 7 |
| Inventory | D = 1000, S = 10, H = 0.5 | EOQ 200, total cost 100 |
| Inventory | Textbook quantity discount (D = 5000, S = 49, i = 20%) | Order 1000 at 4.80, total cost 24,725 |
| Inventory | d = 20, L = 4, σ = 5, 95% service | Safety stock 16.45, reorder point 96.45 |
| Inventory | Newsvendor μ = 100, σ = 20, Cu = 4, Co = 1 | Critical ratio 0.8, order 116.83 |
| Forecasting | 10, 20, 30 with α = 0.5 | Forecasts 10, 15, next 22.5; MAD 12.5; tracking signal 2 |
| Forecasting | 3, 5, 4, 8 | Least-squares line 1.5 + 1.4t |
| Scheduling | 5 jobs, 3 machines, CDS | Order J2 → J5 → J1 → J4 → J3, makespan 42 (also reproduced by an independent Python implementation; the true optimum is 37, which shows CDS is a heuristic) |

## 2. Reference values

The inverse normal function, used for safety stock and the newsvendor model, is checked against standard z-table values (z = 1.6449 at 95%, 1.9600 at 97.5%, −2.3263 at 1%, 3.0902 at 99.9%).

## 3. Brute force on random problems

Hand-solved examples prove the code is right on a few cases. To show the optimal rules are right in general, the tests generate random problems with fixed seeds, so every run is repeatable. They try **every possible solution** and check the rule finds the true best one.

| Claim from theory | Problems | Solutions tried per problem |
|---|---|---|
| SPT minimizes mean flow time | 40 | 720 job orders |
| EDD minimizes maximum lateness | 40 | 720 |
| WSPT minimizes total weighted flow time | 40 | 720 |
| Moore–Hodgson minimizes the number of late jobs | 40 | 720 |
| Johnson's rule minimizes makespan on 2 machines | 40 | 720 |
| CDS gives a valid sequence, never better than the true optimum | 40 | 720 |
| Quantity discount answer is the cheapest of every order size from 1 to 6000 | 40 | 6000 |

## 4. Independent reference implementations

Hand-solved examples and the library could share a misunderstanding. So the main numerical methods are also checked against values computed by **numpy, scipy and statsmodels**, which share no code with this project ([`tools/reference/generate.py`](tools/reference/generate.py) creates [`reference-values.json`](tests/IEToolkit.Tests/Reference/reference-values.json)):

| Method | Reference | Agreement |
|---|---|---|
| Inverse normal (z values), reorder point, newsvendor | `scipy.stats.norm.ppf` | within 1e-8 |
| EOQ and EPQ | `scipy.optimize.minimize_scalar` on the cost function (not the formula) | same cost to 1e-9 |
| Exponential smoothing | `statsmodels` `SimpleExpSmoothing` with the same starting value | within 1e-9, every period |
| Holt's method | `statsmodels` `Holt` with the same starting level and trend | within 1e-9, every period |
| Linear trend | `numpy.polyfit`, refitted each period | within 1e-9, every period |
| Moving average, MAD, MSE, MAPE | `numpy` | within 1e-9 |

## 5. Exact optimum for line balancing

The line balancing rules are heuristics, so the library also has an exact solver (dynamic programming over the sets of tasks that can be done first). The exact solver is checked against a completely different method: trying **every valid task order** and filling stations greedily. Any optimal balance, listed station by station, is one of those orders, so the best of them is the true optimum. Both methods agree on 40 random problems. On 40 larger ones, the optimum is never worse than any rule and never below the theoretical minimum.

## 6. Rules that must always hold

Some checks don't need a known answer, because the result must obey a rule whatever the input:
- **Line balancing:** on 40 random precedence graphs and every rule, each task is assigned exactly once, no station exceeds the cycle time, no task comes before its predecessors, and the station count is never below the theoretical minimum.
- **Flow shop:** no job starts on machine 2 before it finishes on machine 1.
- **EOQ:** no other order quantity is cheaper than Q\*.
- **Holt's method:** on a perfectly straight trend, the forecast error is exactly zero.

## 7. Bad input and boundaries

The library rejects input that has no sensible answer, with a clear message instead of a wrong number. Examples: negative times, a task longer than the cycle time, a precedence loop, a predecessor that doesn't exist, production slower than demand, α outside 0–1.

Boundaries are tested on both sides. A job finishing exactly on its due date is on time. A task exactly as long as the cycle time fits. An EOQ landing exactly on the next price break gets the lower price.

Typed numbers are read strictly: `12.5` and `12,5` both work, so a column pasted from Turkish or English Excel is read correctly. Input that could mean two things, like `1,2,3` or `1.234,5`, is rejected instead of guessed.

## 8. Testing the tests: mutation testing

Passing tests only matter if they would fail when the code is wrong. [Stryker.NET](https://stryker-mutator.io/) checks this on every push: it plants hundreds of small bugs in the library, one at a time (for example `<` becomes `<=`, `+` becomes `−`, or a line is deleted), and runs the tests against each. A planted bug that makes a test fail is **caught**. The share caught is the **mutation score**.

- The latest score is shown on the [Verification page](https://njeysn.github.io/ie-toolkit/verification), with the [full report](https://njeysn.github.io/ie-toolkit/mutation/) listing every planted bug.
- Changes to error message text are not counted, because they can't change a result.
- **The build fails if the score drops below 90%**, so test quality can't quietly slip.
- The first run scored 71%. Each surviving bug was reviewed by hand. That led to new tests for boundaries, input checks, rarely used outputs, error messages that named the wrong input, and a hand-solved CDS example. It also led to removing two pieces of dead code. The second run scored 94%, and the tests added after it close most of the remaining real gaps.

**Why the score isn't 100%:** some planted bugs are *equivalent*. They change the code but can't change any result, so no test can catch them. The surviving ones fall into a few groups, all reviewed by hand rather than hidden:

- **Algebra:** in the least-squares slope, Σ(t − t̄)(y + ȳ) equals Σ(t − t̄)(y − ȳ) because Σ(t − t̄) = 0.
- **Tolerances:** changing `>` to `>=` on a `1e-9` floating-point tolerance only matters for values within a billionth of the limit.
- **Formula boundaries:** the inverse normal switches formulas at p = 0.02425, and both formulas give the same value there.
- **Ties:** when two CDS sub-problems give the same makespan, picking either one is equally correct.
- **Built-in null checks:** removing a null check where LINQ already throws the same exception.

## 9. The website itself

The library tests don't cover the pages, so [bUnit](https://bunit.dev/) component tests render each page and use it the way a person would: choosing a rule, switching to the flow shop tab, adding a job, typing `12,5` into the forecasting data, changing the cycle time until a task no longer fits. Then they check the numbers on screen. The Verification page is also checked to show every known answer as passed.

## 10. Fair comparisons

Every forecast uses only data from before the period it predicts, including the linear trend, which is refitted each period. Fitting one line to all the data and scoring it on that same data would understate its error. The comparison table scores every method on the same periods.

## References

The optimality claims tested by brute force come from these papers:

- Smith, W. E. (1956). Various optimizers for single-stage production. *Naval Research Logistics Quarterly*, 3, 59–66. (SPT and WSPT)
- Jackson, J. R. (1955). *Scheduling a production line to minimize maximum tardiness.* Research Report 43, Management Science Research Project, UCLA. (EDD)
- Moore, J. M. (1968). An n job, one machine sequencing algorithm for minimizing the number of late jobs. *Management Science*, 15(1), 102–109. (Moore–Hodgson)
- Johnson, S. M. (1954). Optimal two- and three-stage production schedules with setup times included. *Naval Research Logistics Quarterly*, 1(1), 61–68.
- Campbell, H. G., Dudek, R. A., & Smith, M. L. (1970). A heuristic algorithm for the n job, m machine sequencing problem. *Management Science*, 16(10), B630–B637. (CDS)
- Helgeson, W. B., & Birnie, D. P. (1961). Assembly line balancing using the ranked positional weight technique. *Journal of Industrial Engineering*, 12(6), 394–398.
- Harris, F. W. (1913). How many parts to make at once. *Factory, The Magazine of Management*, 10(2), 135–136. (EOQ)
- Holt, C. C. (2004). Forecasting seasonals and trends by exponentially weighted moving averages. *International Journal of Forecasting*, 20(1), 5–10. (Reprint of the 1957 report.)

## Running the tests

```bash
dotnet test
```

About 140 tests across the library and the website, in a few seconds. To regenerate the Python reference values:

```bash
pip install numpy scipy statsmodels
python tools/reference/generate.py
```

To run mutation testing locally:

```bash
dotnet tool install --global dotnet-stryker
cd tests/IEToolkit.Tests
dotnet stryker
```
