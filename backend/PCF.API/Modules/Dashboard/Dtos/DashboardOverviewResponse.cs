namespace PCF.API.Modules.Dashboard.Dtos;

public class DashboardOverviewResponse
{
    public string Date { get; set; } = null!;
    public int Days { get; set; }

    // ✅ Keep only the KPI cards required on the old dashboard
    public DashboardKpiDto Kpi { get; set; } = new();

    // ✅ New chart payloads
    public DashboardChartsDto Charts { get; set; } = new();
}

public class DashboardKpiDto
{
    public int SalesOrdersToday { get; set; }
    public int PurchaseOrdersToday { get; set; }
    public int GoodsReceiptsToday { get; set; }
    public int PendingQcLines { get; set; }
    public int DeliveryRoundsToday { get; set; }
    
    // ✅ New Financial KPIs
    public decimal TotalIncome { get; set; }
    public decimal TotalExpense { get; set; }
}

public class DashboardChartsDto
{
    // A) Line charts
    public List<DateValuePointDto> ReceivedPerDay { get; set; } = new();
    public List<DateValuePointDto> OnHandPerDay { get; set; } = new();

    // B) Bar charts
    public List<TopCustomerQtyDto> TopCustomersByQty { get; set; } = new();
    public List<LowStockItemDto> LowStockTop { get; set; } = new();
    
    // ✅ New Top Selling Products chart
    public List<LabelValueDto> TopSellingProducts { get; set; } = new();

    // C) Pie charts
    public List<LabelQtyDto> OrderQtyByCategory { get; set; } = new();
    public List<LabelQtyDto> SalesQtyShareByCustomer { get; set; } = new();   // Top 5 + Others
    public List<LabelQtyDto> PurchaseQtyShareBySupplier { get; set; } = new(); // Top 5 + Others

    // D) Doughnut charts
    public List<LabelValueDto> StockValueLowVsNormal { get; set; } = new(); // 2 segments
    public ReceivedTodayBreakdownDto ReceivedTodayBreakdown { get; set; } = new();
}

public class DateValuePointDto
{
    public string Date { get; set; } = null!; // yyyy-MM-dd
    public decimal Value { get; set; }
}

public class TopCustomerQtyDto
{
    public string CustomerId { get; set; } = null!;
    public string CustomerName { get; set; } = "";
    public string CustomerNameEn { get; set; } = "";
    public string CustomerNameTh { get; set; } = "";
    public decimal Quantity { get; set; }
}

public class LowStockItemDto
{
    public string ProductSkuId { get; set; } = null!;
    public string ProductName { get; set; } = "";
    public string ProductNameEn { get; set; } = "";
    public string ProductNameTh { get; set; } = "";
    public string UomId { get; set; } = null!;
    public string UomName { get; set; } = "";
    public string UomNameEn { get; set; } = "";
    public string UomNameTh { get; set; } = "";
    public decimal CurrentStock { get; set; }
    public decimal ReorderPoint { get; set; }
    public decimal Gap { get; set; } // reorder - current (only > 0)
}

public class LabelQtyDto
{
    public string Label { get; set; } = "";
    public string LabelEn { get; set; } = "";
    public string LabelTh { get; set; } = "";
    public decimal Quantity { get; set; }
}

public class LabelValueDto
{
    public string Label { get; set; } = "";
    public string LabelEn { get; set; } = "";
    public string LabelTh { get; set; } = "";
    public decimal Value { get; set; }
}

public class ReceivedTodayBreakdownDto
{
    public List<LabelQtyDto> ByWarehouse { get; set; } = new();
    public List<LabelQtyDto> ByCategory { get; set; } = new();
}
