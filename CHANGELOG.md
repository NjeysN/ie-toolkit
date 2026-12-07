# Changelog

## v1.0.0 (2026-12-07)

First complete release.

### Modules
- **Scheduling:** FCFS, SPT, LPT, EDD, WSPT, Moore–Hodgson; Johnson's rule and CDS for flow shops; Gantt charts and rule comparison.
- **Line balancing:** cycle time from demand; Largest Candidate Rule, Ranked Positional Weight, most following tasks; exact optimum for up to 20 tasks; efficiency, balance delay, smoothness index.
- **Inventory:** EOQ, EPQ, all-units quantity discounts, reorder point with safety stock, newsvendor; cost curve chart.
- **Forecasting:** moving average, weighted moving average, exponential smoothing, Holt's method, linear trend; MAD, MSE, MAPE, bias, tracking signal; fair out-of-sample comparison.

### Website
- Learn section on every page: the problem, formulas, which method fits which goal, common mistakes, exercises.
- Verification page that runs the known answers and brute-force checks live in the browser, with the latest mutation score.
- Light, dim and dark themes.
- Decimals can be typed as 12.5 or 12,5; ambiguous input is rejected with a message.

### Correctness
- Hand-solved known answers, shared by the tests and the Verification page.
- Brute force on random problems: SPT, EDD, WSPT, Moore–Hodgson and Johnson's rule always match the true optimum.
- Independent reference values from numpy, scipy and statsmodels.
- Exact line balancing solver, checked against an exhaustive search.
- bUnit component tests for every page.
- Mutation testing with Stryker.NET in CI; the build fails below 90%.

### Fixed during development
- Linear trend forecasts were fitted on the data they were scored on, which understated their error. Every forecast now uses only earlier periods.
- `12,5` was read as two numbers. Decimal commas are now supported and ambiguous input is rejected.
- Several error messages named the wrong input (found by mutation testing).
