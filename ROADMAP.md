# Roadmap

Each module ships complete (algorithms, tests, web page) before the next one starts.

## v0.1: Scheduling ✅
- [x] Single machine: FCFS, SPT, LPT, EDD, WSPT, Moore–Hodgson
- [x] Flow shop: Johnson's rule (2 machines), CDS heuristic (m machines)
- [x] Gantt chart and rule comparison table
- [x] CI and automatic deploy to GitHub Pages

## v0.2: Line balancing ✅
- [x] Cycle time from demand and available time
- [x] Largest Candidate Rule, Ranked Positional Weight
- [x] Efficiency, balance delay, smoothness index
- [x] Station chart

## v0.3: Inventory ✅
- [x] EOQ, EPQ, EOQ with quantity discounts
- [x] Reorder point with safety stock (service level)
- [x] Newsvendor model
- [x] Total cost curve chart

## v0.4: Forecasting ✅
- [x] Moving average, weighted moving average
- [x] Linear trend (regression)
- [x] Simple exponential smoothing, Holt's method
- [x] MAD, MSE, MAPE, tracking signal
- [x] Actual vs. forecast chart

## v1.0: Correctness and polish ✅
- [x] Light, dim and dark themes, remembered between visits
- [x] Comparison tables and charts on every page
- [x] Learn sections for students on every page
- [x] Verification page with live known-answer and brute-force checks
- [x] Mutation testing in CI (build fails below 90%)
- [x] Independent reference values from numpy, scipy and statsmodels
- [x] Exact line balancing solver for small problems
- [x] Fair, out-of-sample forecast comparison
- [x] bUnit component tests for the website
- [x] Decimal comma support (12,5) with strict, unambiguous parsing

## Later
- [ ] Assignment problem (Hungarian method)
- [ ] Transportation problem (Northwest corner, VAM)
- [ ] Center-of-gravity facility location
- [ ] Import and export data as CSV
- [ ] Shareable links that save the inputs
- [ ] Seasonal forecasting (Holt–Winters)
- [ ] Publish Core as a NuGet package
