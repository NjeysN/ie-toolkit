using IEToolkit.Core.Inventory;
using IEToolkit.Core.Statistics;

namespace IEToolkit.Tests.Inventory;

public class InventoryModelsTests
{
    [Fact]
    public void Eoq_balances_ordering_and_holding_cost()
    {
        var r = InventoryModels.Eoq(demand: 1000, orderCost: 10, holdingCost: 0.5);

        Assert.Equal(200, r.Quantity, 9);
        Assert.Equal(50, r.OrderingCost, 9);
        Assert.Equal(50, r.HoldingCost, 9);
        Assert.Equal(100, r.TotalCost, 9);
        Assert.Equal(5, r.OrdersPerYear, 9);
    }

    [Fact]
    public void Eoq_is_the_cheapest_quantity()
    {
        var best = InventoryModels.Eoq(1000, 10, 0.5).TotalCost;
        foreach (var q in new[] { 50.0, 150, 199, 201, 300, 800 })
            Assert.True(best <= InventoryModels.CostAt(q, 1000, 10, 0.5).TotalCost);
    }

    [Fact]
    public void Epq_accounts_for_production_rate()
    {
        var r = InventoryModels.Epq(demand: 1000, setupCost: 10, holdingCost: 0.5, productionRate: 2000);

        Assert.Equal(Math.Sqrt(80000), r.Quantity, 9);   // 282.84
        Assert.Equal(Math.Sqrt(80000) / 2, r.MaxInventory, 9);
        Assert.Equal(r.OrderingCost, r.HoldingCost, 9);   // still balanced at the optimum
    }

    [Fact]
    public void Epq_rejects_production_slower_than_demand()
    {
        Assert.Throws<ArgumentException>(() => InventoryModels.Epq(1000, 10, 0.5, 900));
    }

    [Fact]
    public void Quantity_discount_picks_the_cheapest_feasible_break()
    {
        // D = 5000, S = 49, i = 20%: prices 5.00 / 4.80 from 1000 / 4.75 from 2000.
        var r = InventoryModels.QuantityDiscount(5000, 49, 0.2,
            [new PriceBreak(0, 5.00), new PriceBreak(1000, 4.80), new PriceBreak(2000, 4.75)]);

        Assert.Equal(700, r.Options[0].Eoq, 6);
        Assert.Equal(25700, r.Options[0].Cost!.TotalCost, 6);
        Assert.Equal(1000, r.Options[1].Quantity);           // EOQ 714 raised to the break
        Assert.Equal(24725, r.Options[1].Cost!.TotalCost, 6);
        Assert.Equal(24822.5, r.Options[2].Cost!.TotalCost, 6);
        Assert.Equal(1000, r.Best.Quantity);
    }

    [Fact]
    public void Price_is_infeasible_when_its_eoq_passes_the_next_break()
    {
        var r = InventoryModels.QuantityDiscount(100000, 100, 0.1,
            [new PriceBreak(0, 10), new PriceBreak(500, 9)]);

        Assert.False(r.Options[0].Feasible);   // EOQ ≈ 4472, beyond 500, so price 10 never applies
        Assert.True(r.Best.Break.UnitPrice == 9);
    }

    [Fact]
    public void Inverse_normal_matches_table_values()
    {
        Assert.Equal(0, Normal.InverseCdf(0.5), 9);
        Assert.Equal(1.644854, Normal.InverseCdf(0.95), 5);
        Assert.Equal(1.959964, Normal.InverseCdf(0.975), 5);
        Assert.Equal(-2.326348, Normal.InverseCdf(0.01), 5);
        Assert.Equal(3.090232, Normal.InverseCdf(0.999), 5);
    }

    [Fact]
    public void Reorder_point_adds_safety_stock_to_lead_time_demand()
    {
        var r = InventoryModels.ReorderPoint(dailyDemand: 20, leadTime: 4, demandStdDev: 5, serviceLevel: 0.95);

        Assert.Equal(80, r.LeadTimeDemand);
        Assert.Equal(16.4485, r.SafetyStock, 4);
        Assert.Equal(96.4485, r.ReorderPoint, 4);
    }

    [Fact]
    public void Newsvendor_orders_at_the_critical_ratio()
    {
        var r = InventoryModels.Newsvendor(meanDemand: 100, stdDev: 20, underageCost: 4, overageCost: 1);

        Assert.Equal(0.8, r.CriticalRatio, 9);
        Assert.Equal(116.832, r.Quantity, 2);
    }
}
