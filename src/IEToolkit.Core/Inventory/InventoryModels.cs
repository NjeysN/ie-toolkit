using IEToolkit.Core.Statistics;

namespace IEToolkit.Core.Inventory;

/// <summary>Result of an economic order (or production) quantity calculation.</summary>
/// <param name="Quantity">Order or production quantity.</param>
/// <param name="OrderingCost">Annual setup or ordering cost: D/Q × S.</param>
/// <param name="HoldingCost">Annual holding cost: average inventory × H.</param>
/// <param name="PurchaseCost">Annual purchase cost: D × unit price (0 if no price given).</param>
/// <param name="MaxInventory">Highest inventory level reached in a cycle.</param>
/// <param name="OrdersPerYear">D / Q.</param>
public sealed record LotSizeResult(
    double Quantity, double OrderingCost, double HoldingCost, double PurchaseCost,
    double MaxInventory, double OrdersPerYear)
{
    public double TotalCost => OrderingCost + HoldingCost + PurchaseCost;

    /// <summary>Time between orders, as a fraction of a year.</summary>
    public double CycleTimeYears => 1 / OrdersPerYear;   // OrdersPerYear > 0: demand and quantity are validated
}

/// <summary>A price that applies from a minimum order quantity upward.</summary>
public sealed record PriceBreak(double MinQuantity, double UnitPrice);

/// <summary>Evaluation of one price break in a quantity discount problem.</summary>
public sealed record DiscountOption(PriceBreak Break, double Eoq, double Quantity, bool Feasible, LotSizeResult? Cost);

public sealed record DiscountResult(IReadOnlyList<DiscountOption> Options, DiscountOption Best);

public sealed record ReorderPointResult(double LeadTimeDemand, double SafetyStock, double ReorderPoint, double Z);

public sealed record NewsvendorResult(double CriticalRatio, double Z, double Quantity);

/// <summary>Classic deterministic and stochastic inventory models.</summary>
public static class InventoryModels
{
    /// <summary>Economic order quantity: Q* = √(2DS / H).</summary>
    /// <param name="demand">Annual demand D.</param>
    /// <param name="orderCost">Cost per order S.</param>
    /// <param name="holdingCost">Holding cost per unit per year H.</param>
    /// <param name="unitPrice">Optional unit price to include purchase cost.</param>
    public static LotSizeResult Eoq(double demand, double orderCost, double holdingCost, double unitPrice = 0)
    {
        Positive(demand, "Demand"); Positive(orderCost, "Order cost"); Positive(holdingCost, "Holding cost");
        double q = Math.Sqrt(2 * demand * orderCost / holdingCost);
        return CostAt(q, demand, orderCost, holdingCost, unitPrice);
    }

    /// <summary>Annual costs for any order quantity Q (no production rate).</summary>
    public static LotSizeResult CostAt(double quantity, double demand, double orderCost, double holdingCost, double unitPrice = 0)
    {
        Positive(quantity, "Quantity"); Positive(demand, "Demand");
        return new LotSizeResult(quantity, demand / quantity * orderCost, quantity / 2 * holdingCost,
            demand * unitPrice, quantity, demand / quantity);
    }

    /// <summary>Economic production quantity: Q* = √(2DS / (H(1 − d/p))).</summary>
    /// <param name="productionRate">Annual production rate p. Must be greater than demand.</param>
    public static LotSizeResult Epq(double demand, double setupCost, double holdingCost, double productionRate, double unitPrice = 0)
    {
        Positive(demand, "Demand"); Positive(setupCost, "Setup cost"); Positive(holdingCost, "Holding cost");
        if (productionRate <= demand) throw new ArgumentException("Production rate must be greater than demand.");

        double factor = 1 - demand / productionRate;
        double q = Math.Sqrt(2 * demand * setupCost / (holdingCost * factor));
        double maxInv = q * factor;
        return new LotSizeResult(q, demand / q * setupCost, maxInv / 2 * holdingCost,
            demand * unitPrice, maxInv, demand / q);
    }

    /// <summary>
    /// All-units quantity discount. For each price: compute the EOQ with H = i × price, raise it to the
    /// break's minimum if it's below, skip the price if the EOQ is already past the next break,
    /// then pick the lowest total cost including purchase cost.
    /// </summary>
    /// <param name="holdingRate">Holding cost as a fraction of unit price per year (i).</param>
    public static DiscountResult QuantityDiscount(double demand, double orderCost, double holdingRate, IEnumerable<PriceBreak> breaks)
    {
        Positive(demand, "Demand"); Positive(orderCost, "Order cost"); Positive(holdingRate, "Holding rate");
        var sorted = breaks.OrderBy(b => b.MinQuantity).ToList();
        if (sorted.Count == 0) throw new ArgumentException("Add at least one price.");
        if (sorted.Any(b => b.UnitPrice <= 0 || b.MinQuantity < 0)) throw new ArgumentException("Prices must be positive.");

        var options = new List<DiscountOption>();
        for (int i = 0; i < sorted.Count; i++)
        {
            var b = sorted[i];
            double h = holdingRate * b.UnitPrice;
            double eoq = Math.Sqrt(2 * demand * orderCost / h);
            double? nextMin = i + 1 < sorted.Count ? sorted[i + 1].MinQuantity : null;

            // A lower price at a higher break would be used for this quantity, so this price can't apply.
            bool feasible = nextMin is null || eoq < nextMin.Value;
            double q = Math.Max(eoq, Math.Max(b.MinQuantity, 1e-9));
            options.Add(new DiscountOption(b, eoq, q, feasible,
                feasible ? CostAt(q, demand, orderCost, h, b.UnitPrice) : null));
        }

        var best = options.Where(o => o.Feasible).MinBy(o => o.Cost!.TotalCost)!;
        return new DiscountResult(options, best);
    }

    /// <summary>Reorder point with normally distributed daily demand: ROP = d·L + z·σ_d·√L.</summary>
    /// <param name="dailyDemand">Average demand per period d.</param>
    /// <param name="leadTime">Lead time L, in periods.</param>
    /// <param name="demandStdDev">Standard deviation of demand per period σ_d.</param>
    /// <param name="serviceLevel">Probability of no stockout during lead time, e.g. 0.95.</param>
    public static ReorderPointResult ReorderPoint(double dailyDemand, double leadTime, double demandStdDev, double serviceLevel)
    {
        if (dailyDemand < 0 || leadTime < 0 || demandStdDev < 0) throw new ArgumentException("Values can't be negative.");
        double z = Normal.InverseCdf(serviceLevel);
        double ss = z * demandStdDev * Math.Sqrt(leadTime);
        double ltd = dailyDemand * leadTime;
        return new ReorderPointResult(ltd, ss, ltd + ss, z);
    }

    /// <summary>Newsvendor model with normal demand: order Q = μ + zσ where Φ(z) = Cu / (Cu + Co).</summary>
    /// <param name="underageCost">Cost of one unit short (lost profit) Cu.</param>
    /// <param name="overageCost">Cost of one unit left over Co.</param>
    public static NewsvendorResult Newsvendor(double meanDemand, double stdDev, double underageCost, double overageCost)
    {
        Positive(underageCost, "Underage cost"); Positive(overageCost, "Overage cost");
        if (stdDev < 0) throw new ArgumentException("Standard deviation can't be negative.");
        double cr = underageCost / (underageCost + overageCost);
        double z = Normal.InverseCdf(cr);
        return new NewsvendorResult(cr, z, Math.Max(0, meanDemand + z * stdDev));
    }

    private static void Positive(double v, string name)
    {
        if (!(v > 0)) throw new ArgumentException($"{name} must be positive.");
    }
}
