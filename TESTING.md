# How IE Toolkit is tested

A tool that gives wrong answers is worse than no tool. Every method is checked in four ways, and all checks run automatically on every push through [GitHub Actions](https://github.com/NjeysN/ie-toolkit/actions/workflows/ci.yml). If any check fails, the site is not deployed.

You can also see the checks run live in your browser on the **[Verification page](https://njeysn.github.io/ie-toolkit/verification)**.

## 1. Known answers (hand-solved examples)

Each module has small problems solved by hand, step by step, before the code was written. The tests check the exact sequence, station layout or value, not just "close enough".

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

## 4. Rules that must always hold

Some checks don't need a known answer, because the result must obey a rule whatever the input:
- **Line balancing:** on 40 random precedence graphs and every rule, each task is assigned exactly once, no station exceeds the cycle time, no task comes before its predecessors, and the station count is never below the theoretical minimum.
- **Flow shop:** no job starts on machine 2 before it finishes on machine 1.
- **EOQ:** no other order quantity is cheaper than Q\*.
- **Holt's method:** on a perfectly straight trend, the forecast error is exactly zero.

## 5. Bad input

The library rejects input that has no sensible answer, with a clear message instead of a wrong number. Examples: negative times, a task longer than the cycle time, a precedence loop, a predecessor that doesn't exist, production slower than demand, α outside 0–1.

## Running the tests

```bash
dotnet test
```

48 tests, about 5 seconds.
