"""Independent reference values for IE Toolkit's tests.

Everything here comes from numpy, scipy and statsmodels, not from the C# code, so the tests compare two
independent implementations. EOQ and EPQ are found by numerical minimization of the cost function instead of
the closed-form formula. Run from the repository root:

    pip install numpy scipy statsmodels
    python tools/reference/generate.py

It rewrites tests/IEToolkit.Tests/Reference/reference-values.json.
"""
import json
import math
from pathlib import Path

import numpy as np
import scipy
import statsmodels
from scipy.optimize import minimize_scalar
from scipy.stats import norm
from statsmodels.tsa.holtwinters import Holt, SimpleExpSmoothing

DEMAND = [112, 118, 132, 129, 121, 135, 148, 148, 136, 119, 104, 118, 115, 126, 141, 135]
TREND = [20, 23, 22, 27, 29, 28, 33, 35, 34, 39]


def eoq_numeric(d, s, h):
    cost = lambda q: d / q * s + q / 2 * h
    r = minimize_scalar(cost, bounds=(1e-6, 100 * d), method="bounded", options={"xatol": 1e-10})
    return {"demand": d, "orderCost": s, "holdingCost": h, "quantity": r.x, "cost": r.fun}


def epq_numeric(d, s, h, p):
    cost = lambda q: d / q * s + q * (1 - d / p) / 2 * h
    r = minimize_scalar(cost, bounds=(1e-6, 100 * d), method="bounded", options={"xatol": 1e-10})
    return {"demand": d, "setupCost": s, "holdingCost": h, "productionRate": p, "quantity": r.x, "cost": r.fun}


def ses(data, alpha):
    # Same start as IE Toolkit: the forecast for period 2 is the actual value of period 1.
    fit = SimpleExpSmoothing(np.asarray(data, float), initialization_method="known",
                             initial_level=data[0]).fit(smoothing_level=alpha, optimized=False)
    fitted = list(fit.fittedvalues)  # fitted[t] = forecast for period t + 1, made before seeing it
    return {"data": data, "alpha": alpha, "forecasts": fitted[1:], "next": float(fit.forecast(1)[0])}


def holt(data, alpha, beta):
    # IE Toolkit starts with level = A1 and trend = A2 - A1 after period 1. statsmodels takes the state
    # before period 1, so start one step earlier: level A1 - (A2 - A1), trend A2 - A1.
    b0 = data[1] - data[0]
    fit = Holt(np.asarray(data, float), initialization_method="known", initial_level=data[0] - b0,
               initial_trend=b0).fit(smoothing_level=alpha, smoothing_trend=beta, optimized=False)
    fitted = list(fit.fittedvalues)
    return {"data": data, "alpha": alpha, "beta": beta, "forecasts": fitted[1:], "next": float(fit.forecast(1)[0])}


def linear_trend(data):
    # One step ahead: the forecast for period t + 1 uses a least-squares line through periods 1..t.
    forecasts = []
    for t in range(2, len(data) + 1):
        slope, intercept = np.polyfit(np.arange(1, t + 1), data[:t], 1)
        forecasts.append(intercept + slope * (t + 1))
    return {"data": data, "forecasts": forecasts[:-1], "next": forecasts[-1]}


def moving_average(data, n):
    forecasts = [float(np.mean(data[t - n:t])) for t in range(n, len(data) + 1)]
    actual = np.asarray(data[n:], float)
    errors = actual - np.asarray(forecasts[:-1])
    return {"data": data, "periods": n, "forecasts": forecasts[:-1], "next": forecasts[-1],
            "mad": float(np.mean(np.abs(errors))), "mse": float(np.mean(errors ** 2)),
            "mape": float(np.mean(np.abs(errors / actual)) * 100)}


reference = {
    "generatedWith": {"numpy": np.__version__, "scipy": scipy.__version__, "statsmodels": statsmodels.__version__},
    "inverseNormal": [{"p": p, "z": float(norm.ppf(p))}
                      for p in [0.001, 0.01, 0.025, 0.05, 0.1, 0.2, 0.3, 0.5, 0.7, 0.8, 0.9, 0.95, 0.975, 0.99, 0.999]],
    "reorderPoint": [{"dailyDemand": d, "leadTime": L, "stdDev": sd, "serviceLevel": sl,
                      "reorderPoint": d * L + float(norm.ppf(sl)) * sd * math.sqrt(L)}
                     for d, L, sd, sl in [(20, 4, 5, 0.95), (35, 7, 12, 0.99), (8, 2.5, 3, 0.9)]],
    "newsvendor": [{"mean": m, "stdDev": sd, "underage": cu, "overage": co,
                    "quantity": m + float(norm.ppf(cu / (cu + co))) * sd}
                   for m, sd, cu, co in [(100, 20, 4, 1), (500, 80, 1, 3), (60, 15, 2.5, 2.5)]],
    "eoq": [eoq_numeric(1000, 10, 0.5), eoq_numeric(5000, 49, 1), eoq_numeric(24000, 75, 3.2)],
    "epq": [epq_numeric(1000, 10, 0.5, 2000), epq_numeric(12000, 150, 2, 30000)],
    "exponentialSmoothing": [ses(DEMAND, 0.3), ses(DEMAND, 0.8), ses(TREND, 0.5)],
    "holt": [holt(DEMAND, 0.3, 0.2), holt(TREND, 0.5, 0.3), holt(TREND, 0.9, 0.1)],
    "linearTrend": [linear_trend(DEMAND), linear_trend(TREND)],
    "movingAverage": [moving_average(DEMAND, 3), moving_average(TREND, 4)],
}

out = Path(__file__).resolve().parents[2] / "tests" / "IEToolkit.Tests" / "Reference" / "reference-values.json"
out.write_text(json.dumps(reference, indent=2) + "\n", encoding="utf-8")
print(f"Wrote {out}")
