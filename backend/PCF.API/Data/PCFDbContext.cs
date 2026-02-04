using Microsoft.EntityFrameworkCore;
using PCF.API.Modules.Auth;
using PCF.API.Models;

namespace PCF.API.Data;

/// <summary>
/// PCF Database Context - manages all entities and database configuration
/// Entity configurations are separated into individual files in Configurations/ folder
/// </summary>
public class PCFDbContext(DbContextOptions<PCFDbContext> options) : DbContext(options), IAuthDbContext
{
    public virtual DbSet<Bom> Boms { get; set; }

    public virtual DbSet<BomLine> BomLines { get; set; }

    public virtual DbSet<DeliveryOrder> DeliveryOrders { get; set; }

    public virtual DbSet<DeliveryOrderLine> DeliveryOrderLines { get; set; }

    public virtual DbSet<MaterialRequisition> MaterialRequisitions { get; set; }

    public virtual DbSet<MaterialRequisitionLine> MaterialRequisitionLines { get; set; }

    public virtual DbSet<ProductionBatch> ProductionBatches { get; set; }

    public virtual DbSet<ProductionLine> ProductionLines { get; set; }

    public virtual DbSet<ProductionLineCustomer> ProductionLineCustomers { get; set; }

    public virtual DbSet<UserProductionLine> UserProductionLines { get; set; }

    public virtual DbSet<ProductionOrder> ProductionOrders { get; set; }

    public virtual DbSet<QualityInspection> QualityInspections { get; set; }

    public virtual DbSet<RejectStock> RejectStocks { get; set; }

    public virtual DbSet<StockLot> StockLots { get; set; }

    public virtual DbSet<StockMove> StockMoves { get; set; }

    public virtual DbSet<StockMoveType> StockMoveTypes { get; set; }
    public virtual DbSet<SalesOrderUpload> SalesOrderUploads { get; set; }
    public virtual DbSet<ProductSkuUom> ProductSkuUoms { get; set; }
    public virtual DbSet<Customer> Customers { get; set; }

    public virtual DbSet<CustomerBranch> CustomerBranchs { get; set; }

    public virtual DbSet<GoodsReceipt> GoodsReceipts { get; set; }

    public virtual DbSet<GoodsReceiptLine> GoodsReceiptLines { get; set; }

    public virtual DbSet<SalesOrder> SalesOrders { get; set; }

    public virtual DbSet<SalesOrderLine> SalesOrderLines { get; set; }

    public virtual DbSet<Warehouse> Warehouses { get; set; }
    public DbSet<ProductSku> ProductSkus { get; set; } = null!;
    public DbSet<Region> Regions { get; set; } = null!;
    public DbSet<DeliveryRound> DeliveryRounds { get; set; } = null!;
    public DbSet<Allocation> Allocations { get; set; } = null!;
    public DbSet<CustomerPriceList> CustomerPriceLists { get; set; } = null!;

    // Authentication & Authorization DbSets
    public DbSet<CustomerBranch> CustomerBranches { get; set; } = null!;
    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Role> Roles { get; set; } = null!;
    public DbSet<Permission> Permissions { get; set; } = null!;
    public DbSet<UserRole> UserRoles { get; set; } = null!;
    public DbSet<RolePermission> RolePermissions { get; set; } = null!;
    public DbSet<UserPermission> UserPermissions { get; set; } = null!;
    public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;
    public DbSet<LoginSession> LoginSessions { get; set; } = null!;
    public DbSet<LoginHistory> LoginHistories { get; set; } = null!;
    public DbSet<AuditLog> AuditLogs { get; set; } = null!;
    public DbSet<EmailVerificationRequest> EmailVerificationRequests { get; set; } = null!;

    // Master Data DbSets
    public DbSet<Product> Products { get; set; } = null!;
    public DbSet<PurchaseOrderLine> PurchaseOrderLines { get; set; } = null!;
    public DbSet<PurchaseOrder> PurchaseOrders { get; set; } = null!;
    public DbSet<Supplier> Suppliers { get; set; } = null!;
    public DbSet<SupplierProduct> SupplierProducts { get; set; } = null!;
    public DbSet<UOM> UOMs { get; set; } = null!;

// Location DbSets
    public DbSet<Geography> Geographies { get; set; } = null!;
    public DbSet<Province> Provinces { get; set; } = null!;
    public DbSet<District> Districts { get; set; } = null!;
    public DbSet<SubDistrict> SubDistricts { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all entity configurations from current assembly
        // This will automatically find and apply all IEntityTypeConfiguration<T> classes
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PCFDbContext).Assembly);
    }
}
