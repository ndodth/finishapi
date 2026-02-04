using PCF.API.Extensions;
using PCF.API.Modules.Auth; // New Auth Module
using PCF.API.Data;
using PCF.API.Modules.Auth.Services;
using PCF.API.Modules.Bom.Services;
// For IAuthService and AuthService
using PCF.API.Modules.Products.Services;
using PCF.API.Modules.Role.Services;
using PCF.API.Modules.Supplier.Services;
using PCF.API.Modules.UOM.Services; // For Master Services
using PCF.API.Modules.User.Services;
using PCF.API.Modules.ProductSku.Services;
using PCF.API.Modules.Purchase.Services;
using PCF.API.Modules.Customer.Services;
using PCF.API.Modules.Location.Services;
using PCF.API.Modules.ProductSkuUom.Services;
using PCF.API.Modules.Receiving.Services;
using PCF.API.Modules.SalesOrder.Services;
using PCF.API.Modules.Warehouse.Services;
using PCF.API.Modules.Production.Services;
using PCF.API.Modules.MaterialRequisition.Services;
using PCF.API.Modules.StockLot.Services;
using PCF.API.Modules.ProductionBatch.Services;
using PCF.API.Modules.GoodsReceipts.Services;
using PCF.API.Utils;
using PCF.API.Modules.PurchaseOrders.Services;
using PCF.API.Modules.DeliveryOrder.Services;
using PCF.API.Modules.StockMove.Services;
using PCF.API.Middleware;
using PCF.API.Modules.Dashboard.Services;
using QuestPDF.Infrastructure;
using QuestPDF.Drawing;

var builder = WebApplication.CreateBuilder(args);
UploadUtils.Init(builder.Configuration);

// Add services to the container.
builder.Services.AddOpenApi();
// Configure Kestrel to use a different port
builder.WebHost.ConfigureKestrel(options =>
{
    // Configure to listen on port 5070 based on environment
    if (builder.Environment.IsDevelopment())
    {
        options.ListenLocalhost(int.Parse(builder.Configuration["Configure:Port"] ?? throw new Exception("Internal Server Error")));
    }
    else
    {
        options.ListenAnyIP(int.Parse(builder.Configuration["Configure:Port"] ?? throw new Exception("Internal Server Error")));
    }
});
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Add database services
builder.Services.AddDatabase(builder.Configuration);


// Add Auth services from the new module
builder.Services.AddScoped<IAuthDbContext, PCFDbContext>();
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IRefreshTokenHasher, RefreshTokenHasher>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IAuthService, AuthService>(); // Register the main service
builder.Services.AddScoped<ISupplierService, SupplierService>(); // Register the Supplier service
builder.Services.AddScoped<IUomService, UomService>(); // Register the Uom service
builder.Services.AddScoped<IProductService, ProductService>(); // Register the Product service
builder.Services.AddScoped<IUserService, UserService>(); // Register the User service
builder.Services.AddScoped<IPurchaseService, PurchaseService>(); // Register the Purchase service
builder.Services.AddScoped<IRoleService, RoleService>(); // Register the Role service
builder.Services.AddScoped<IProductSkuService, ProductSkuService>(); // Register the ProductSku service
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<ICustomerBranchService, CustomerBranchService>();
builder.Services.AddScoped<IGeographyService, GeographyService>();
builder.Services.AddScoped<IProvinceService, ProvinceService>();
builder.Services.AddScoped<IDistrictService, DistrictService>();
builder.Services.AddScoped<ISubDistrictService, SubDistrictService>();
builder.Services.AddScoped<IProductSkuUomService, ProductSkuUomService>();
builder.Services.AddScoped<IReceivingService, ReceivingService>();
builder.Services.AddScoped<ISalesOrderService, SalesOrderService>(); // Register the SalesOrder service
builder.Services.AddScoped<IBomService, BomService>(); // Register the Bom service
builder.Services.AddScoped<IWarehouseService, WarehouseService>();
builder.Services.AddScoped<IProductionOrderService, ProductionOrderService>(); // Register the ProductionOrder service
builder.Services.AddScoped<IMaterialRequisitionService, MaterialRequisitionService>(); // Register the MaterialRequisition service
builder.Services.AddScoped<IStockLotService, StockLotService>(); // Register the StockLot service
builder.Services.AddScoped<IProductionBatchService, ProductionBatchService>(); // Register the ProductionBatch service
builder.Services.AddScoped<IGoodsReceiptService, GoodsReceiptService>();
builder.Services.AddScoped<IUomConversionService, UomConversionService>(); // Register the UOM Conversion service
builder.Services.AddScoped<IPurchaseOrdersService, PurchaseOrdersService>();
builder.Services.AddScoped<IDeliveryOrderService, DeliveryOrderService>(); // Register the DeliveryOrder service
builder.Services.AddScoped<IStockMoveService, StockMoveService>(); // Register the StockMove service
builder.Services.AddScoped<IDashboardService, DashboardService>();

builder.Services.AddControllers(); // Add MVC controllers
QuestPDF.Settings.License = LicenseType.Community;
var app = builder.Build();
var fontDir = Path.Combine(app.Environment.ContentRootPath, "Resources", "Fonts");

FontManager.RegisterFont(File.OpenRead(Path.Combine(fontDir, "THSarabunNew.ttf")));
FontManager.RegisterFont(File.OpenRead(Path.Combine(fontDir, "THSarabunNew Bold.ttf")));
// Migrate database on startup
await app.MigrateDatabase();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Use CORS
app.UseCors();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseHttpsRedirection();
app.UseStaticFiles();

app.MapControllers(); 




app.Run();


