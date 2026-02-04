using Microsoft.EntityFrameworkCore;
using PCF.API.Data;
using PCF.API.Modules.SalesOrder.Dtos;
using ClosedXML.Excel;
using System.Net.Http;
using System.Net.Http.Headers;
using PCF.API.Models;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using System.Text;
using Microsoft.Extensions.Logging;
using SkiaSharp;
using RapidOcrNet;

namespace PCF.API.Modules.SalesOrder.Services;

public partial class SalesOrderService : ISalesOrderService
{
    private readonly PCFDbContext _context;
    private readonly ILogger<SalesOrderService> _logger;
    private readonly IWebHostEnvironment _env;

    public SalesOrderService(PCFDbContext context, ILogger<SalesOrderService> logger, IWebHostEnvironment env)
    {
        _context = context;
        _logger = logger;
        _env = env;
    }

    public async Task<PagedResult<SalesOrderListItemDto>> GetSalesOrdersAsync(SalesOrderListQuery q)
    {
        var page = q.Page <= 0 ? 1 : q.Page;
        var pageSize = q.PageSize <= 0 ? 20 : q.PageSize;

        var query = _context.SalesOrders
            .AsNoTracking()
            .AsQueryable();

        if (q.FromDate.HasValue)
        {
            var fromUtc = DateTime.SpecifyKind(
                q.FromDate.Value.Date,
                DateTimeKind.Utc
            );

            query = query.Where(x => x.OrderDate >= fromUtc);
        }

        if (q.ToDate.HasValue)
        {
            var toUtcExclusive = DateTime.SpecifyKind(
                q.ToDate.Value.Date.AddDays(1),
                DateTimeKind.Utc
            );

            query = query.Where(x => x.OrderDate < toUtcExclusive);
        }

        if (!string.IsNullOrWhiteSpace(q.Status))
        {
            query = query.Where(x => x.Status == q.Status);
        }

        var total = await query.CountAsync();

        // Header projection (แนบ id+name/code)
        var headers = await query
            .OrderByDescending(x => x.OrderDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new SalesOrderListItemDto
            {
                Id = x.Id,

                CustomerId = x.CustomerId,
                CustomerCode = x.Customer.Code,
                CustomerName = x.Customer.Name,

                WarehouseId = x.WarehouseId,
                WarehouseCode = x.Warehouse != null ? x.Warehouse.Code : null,
                WarehouseName = x.Warehouse != null ? x.Warehouse.Name : null,

                OrderDate = x.OrderDate,
                DeliveryDate = x.DeliveryDate,
                Status = x.Status,
                PaymentTerms = x.PaymentTerms,
                Notes = x.Notes,
                TotalAmount = x.TotalAmount,

                Lines = null
            })
            .ToListAsync();

        if (q.IncludeLines && headers.Count > 0)
        {
            var orderIds = headers.Select(h => h.Id).ToList();

            // ดึง lines ทั้งหมดของ orders หน้านี้ พร้อม ref name
            var lines = await _context.SalesOrderLines
                .AsNoTracking()
                .Where(l => orderIds.Contains(l.OrderId))
                .Select(l => new SalesOrderLineDto
                {
                    Id = l.Id,
                    OrderId = l.OrderId,

                    ProductSkuId = l.ProductSkuId,
                    ProductSkuCode = l.ProductSku != null ? l.ProductSku.SkuCode : null,
                    ProductName = l.ProductSku != null ? l.ProductSku.Name : null,

                    UomId = l.UomId,
                    UomCode = l.Uom != null ? l.Uom.Code : null,
                    UomName = l.Uom != null ? l.Uom.Name : null,

                    CustomerBranchId = l.CustomerBranchId,
                    CustomerBranchCode = null,
                    CustomerBranchName = null,

                    WarehouseId = l.WarehouseId,
                    WarehouseCode = l.Warehouse != null ? l.Warehouse.Code : null,
                    WarehouseName = l.Warehouse != null ? l.Warehouse.Name : null,

                    RegionId = l.RegionId,
                    RegionName = l.Region != null ? l.Region.Name : null,

                    Quantity = l.Quantity,
                    UnitPrice = l.UnitPrice,
                    DiscountPercent = l.DiscountPercent,
                    DiscountAmount = l.DiscountAmount,
                    LineTotal = l.LineTotal,

                    Notes = l.Notes,
                    DocNo = l.DocNo,

                    CommissionPercent = l.CommissionPercent,
                    CommissionAmount = l.CommissionAmount,
                    Payback = l.Payback
                })
                .ToListAsync();

            // เติม CustomerBranch (เพราะ SalesOrderLine ไม่มี nav property ไป CustomerBranch)
            var branchIds = lines.Where(x => !string.IsNullOrWhiteSpace(x.CustomerBranchId))
                                 .Select(x => x.CustomerBranchId!)
                                 .Distinct()
                                 .ToList();

            Dictionary<string, (string Code, MultiLangString Name)> branchMap = new();
            if (branchIds.Count > 0)
            {
                var branches = await _context.CustomerBranches
                    .AsNoTracking()
                    .Where(b => branchIds.Contains(b.Id))
                    .Select(b => new { b.Id, b.Code, b.Name })
                    .ToListAsync();

                branchMap = branches.ToDictionary(x => x.Id, x => (x.Code, x.Name));
            }

            foreach (var ln in lines)
            {
                if (!string.IsNullOrWhiteSpace(ln.CustomerBranchId) && branchMap.TryGetValue(ln.CustomerBranchId!, out var b))
                {
                    ln.CustomerBranchCode = b.Code;
                    ln.CustomerBranchName = b.Name;
                }
            }

            var linesByOrder = lines.GroupBy(x => x.OrderId).ToDictionary(g => g.Key, g => g.ToList());
            foreach (var h in headers)
            {
                h.Lines = linesByOrder.TryGetValue(h.Id, out var ls) ? ls : new List<SalesOrderLineDto>();
            }
        }

        // ✅ Check ว่าแต่ละ SO มี PurchaseOrder แล้วหรือยัง (เช็คจาก Notes ที่เก็บ SalesOrderIds)
        if (headers.Count > 0)
        {
            var orderIds = headers.Select(h => h.Id).ToList();
            
            // ดึง PO ทั้งหมดที่มี Notes มี SO ID ของเรา
            var posWithNotes = await _context.PurchaseOrders
                .AsNoTracking()
                .Where(po => po.Notes != null && po.Status == "CONFIRMED")
                .Select(po => po.Notes!)
                .ToListAsync();
            
            // สร้าง HashSet ของ SO IDs ที่มี PO สร้างแล้ว
            var soIdsWithPo = new HashSet<string>();
            foreach (var notes in posWithNotes)
            {
                // Notes format: "Created from SalesOrderIds: SO-xxx, SO-yyy"
                foreach (var soId in orderIds)
                {
                    if (notes.Contains(soId))
                    {
                        soIdsWithPo.Add(soId);
                    }
                }
            }
            
            // ตั้งค่า HasPurchaseOrder
            foreach (var h in headers)
            {
                h.HasPurchaseOrder = soIdsWithPo.Contains(h.Id);
            }
        }

        return new PagedResult<SalesOrderListItemDto>
        {
            Items = headers,
            Page = page,
            PageSize = pageSize,
            Total = total
        };
    }

    public async Task<SalesOrderDetailDto?> GetSalesOrderByIdAsync(string id, bool includeLines = true)
    {
        var header = await _context.SalesOrders
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new SalesOrderDetailDto
            {
                Id = x.Id,

                CustomerId = x.CustomerId,
                CustomerCode = x.Customer.Code,
                CustomerName = x.Customer.Name,

                WarehouseId = x.WarehouseId,
                WarehouseCode = x.Warehouse != null ? x.Warehouse.Code : null,
                WarehouseName = x.Warehouse != null ? x.Warehouse.Name : null,

                OrderDate = x.OrderDate,
                DeliveryDate = x.DeliveryDate,
                Status = x.Status,
                PaymentTerms = x.PaymentTerms,
                Notes = x.Notes,
                TotalAmount = x.TotalAmount,

                Lines = new List<SalesOrderLineDto>()
            })
            .FirstOrDefaultAsync();

        if (header == null) return null;

        // Check HasPurchaseOrder (Any status)
        var marker = $"[SO_ID:{id}]";
        header.HasPurchaseOrder = await _context.PurchaseOrders
            .AsNoTracking()
            .AnyAsync(p => p.Notes != null && p.Notes.Contains(marker));

        if (!includeLines) return header;

        var lines = await _context.SalesOrderLines
            .AsNoTracking()
            .Where(l => l.OrderId == id)
            .Select(l => new SalesOrderLineDto
            {
                Id = l.Id,
                OrderId = l.OrderId,

                ProductSkuId = l.ProductSkuId,
                ProductSkuCode = l.ProductSku != null ? l.ProductSku.SkuCode : null,
                ProductName = l.ProductSku != null ? l.ProductSku.Name : null,

                UomId = l.UomId,
                UomCode = l.Uom != null ? l.Uom.Code : null,
                UomName = l.Uom != null ? l.Uom.Name : null,

                CustomerBranchId = l.CustomerBranchId,
                CustomerBranchCode = null,
                CustomerBranchName = null,

                WarehouseId = l.WarehouseId,
                WarehouseCode = l.Warehouse != null ? l.Warehouse.Code : null,
                WarehouseName = l.Warehouse != null ? l.Warehouse.Name : null,

                RegionId = l.RegionId,
                RegionName = l.Region != null ? l.Region.Name : null,

                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                DiscountPercent = l.DiscountPercent,
                DiscountAmount = l.DiscountAmount,
                LineTotal = l.LineTotal,

                Notes = l.Notes,
                DocNo = l.DocNo,

                CommissionPercent = l.CommissionPercent,
                CommissionAmount = l.CommissionAmount,
                Payback = l.Payback
            })
            .ToListAsync();

        // เติม CustomerBranch ชื่อ/โค้ด
        var branchIds = lines.Where(x => !string.IsNullOrWhiteSpace(x.CustomerBranchId))
                             .Select(x => x.CustomerBranchId!)
                             .Distinct()
                             .ToList();

        if (branchIds.Count > 0)
        {
            var branches = await _context.CustomerBranches
                .AsNoTracking()
                .Where(b => branchIds.Contains(b.Id))
                .Select(b => new { b.Id, b.Code, b.Name })
                .ToListAsync();

            var map = branches.ToDictionary(x => x.Id, x => x);

            foreach (var ln in lines)
            {
                if (!string.IsNullOrWhiteSpace(ln.CustomerBranchId) && map.TryGetValue(ln.CustomerBranchId!, out var b))
                {
                    ln.CustomerBranchCode = b.Code;
                    ln.CustomerBranchName = b.Name;
                }
            }
        }

        header.Lines = lines;
        return header;
    }

    public async Task<SalesOrderDetailDto?> GetLatestByCustomerAsync(string customerId)
    {
        var lastOrder = await _context.SalesOrders
            .AsNoTracking()
            .Where(x => x.CustomerId == customerId && x.Status != "CANCELLED")
            .OrderByDescending(x => x.OrderDate)
            .ThenByDescending(x => x.CreatedAt)
            .Select(x => new { x.Id })
            .FirstOrDefaultAsync();

        if (lastOrder == null) return null;

        return await GetSalesOrderByIdAsync(lastOrder.Id, includeLines: true);
    }

    public async Task<SalesOrderCreateResponse> CreateAsync(SalesOrderCreateRequest req, string currentUserId)
    {
        if (req == null) throw new ArgumentNullException(nameof(req));
        if (req.Lines == null || req.Lines.Count == 0)
            throw new ArgumentException("Lines is required.");

        // basic master-data validation (กัน FK พังตอน Save)
        var customerExists = await _context.Customers.AsNoTracking().AnyAsync(x => x.Id == req.CustomerId);
        if (!customerExists)
            throw new InvalidOperationException($"CustomerId not found: {req.CustomerId}");

        // ตรวจ SKU/UOM แบบ bulk
        var skuIds = req.Lines.Select(l => l.ProductSkuId).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
        var uomIds = req.Lines.Select(l => l.UomId).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();

        var existingSkuIds = await _context.ProductSkus.AsNoTracking()
            .Where(x => skuIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync();

        var missingSkus = skuIds.Except(existingSkuIds).ToList();
        if (missingSkus.Count > 0)
            throw new InvalidOperationException($"ProductSkuId not found: {string.Join(", ", missingSkus)}");

        var existingUomIds = await _context.UOMs.AsNoTracking()
            .Where(x => uomIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync();

        var missingUoms = uomIds.Except(existingUomIds).ToList();
        if (missingUoms.Count > 0)
            throw new InvalidOperationException($"UomId not found: {string.Join(", ", missingUoms)}");

        var now = DateTime.UtcNow;
        var status = string.IsNullOrWhiteSpace(req.Status) ? "DRAFT" : req.Status!.Trim();

        // 1) สร้าง header ก่อน (ไม่ต้อง set Id เพราะ DB generate)
        var order = new PCF.API.Models.SalesOrder
        {
            Id = null!,
            CustomerId = req.CustomerId,
            WarehouseId = req.WarehouseId ?? "WH-00001", // ✅ Set default WH-00001
            OrderDate = req.OrderDate ?? now,
            DeliveryDate = req.DeliveryDate.HasValue
                ? DateTime.SpecifyKind(req.DeliveryDate.Value, DateTimeKind.Utc)
                : null,
            Status = status,
            PaymentTerms = req.PaymentTerms,
            Notes = req.Notes,
            TotalAmount = req.TotalAmount, // ถ้าไม่ส่งมา เราจะคำนวณหลังทำ lines
            CreatedAt = now,
            //CreatedBy = currentUserId,
            UpdatedAt = now,
            //UpdatedBy = currentUserId
        };

        using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            _context.SalesOrders.Add(order);
            await _context.SaveChangesAsync(); // ✅ ให้ DB สร้าง id ก่อน

            // 2) สร้าง lines โดยใช้ order.Id ที่ได้มาแล้ว
            decimal computedTotal = 0m;

            // ✅ ดึง SellingPrice จาก ProductSku สำหรับ SKU ที่ไม่มี UnitPrice
            var skuIdsNeedingPrice = req.Lines
                .Where(l => (!l.UnitPrice.HasValue || l.UnitPrice.Value == 0))
                .Select(l => l.ProductSkuId)
                .Distinct()
                .ToList();

            var skuPrices = new Dictionary<string, decimal>();
            if (skuIdsNeedingPrice.Count > 0)
            {
                skuPrices = await _context.ProductSkus
                    .AsNoTracking()
                    .Where(s => skuIdsNeedingPrice.Contains(s.Id) && s.SellingPrice.HasValue)
                    .ToDictionaryAsync(s => s.Id, s => s.SellingPrice ?? 0m);
            }

            foreach (var l in req.Lines)
            {
                var qty = l.Quantity;
                // ✅ ถ้า UnitPrice ไม่ได้ส่งมา หรือเป็น 0 ให้ใช้ SellingPrice จาก ProductSku
                var unitPrice = l.UnitPrice.HasValue && l.UnitPrice.Value > 0
                    ? l.UnitPrice.Value
                    : (skuPrices.TryGetValue(l.ProductSkuId, out var sellingPrice) ? sellingPrice : 0m);
                var discountAmount = l.DiscountAmount ?? 0m;
                var discountPercent = l.DiscountPercent ?? 0m;

                decimal lineTotal = l.LineTotal ?? (
                    (qty * unitPrice) - ((qty * unitPrice) * (discountPercent / 100m)) - discountAmount
                );

                computedTotal += lineTotal;

                var line = new PCF.API.Models.SalesOrderLine
                {
                    Id = null!,
                    OrderId = order.Id,
                    ProductSkuId = l.ProductSkuId,
                    CustomerBranchId = l.CustomerBranchId,
                    Quantity = l.Quantity,
                    UomId = l.UomId,
                    UnitPrice = unitPrice,
                    DiscountPercent = l.DiscountPercent,
                    DiscountAmount = l.DiscountAmount,
                    LineTotal = lineTotal,
                    Notes = l.Notes,
                    DocNo = l.DocNo,
                    WarehouseId = l.WarehouseId,
                    RegionId = l.RegionId,
                    CommissionPercent = l.CommissionPercent,
                    CommissionAmount = l.CommissionAmount,
                    Payback = l.Payback,
                    CreatedAt = now,
                    //CreatedBy = currentUserId,
                };

                _context.SalesOrderLines.Add(line);
            }

            // 3) ถ้า TotalAmount ไม่ได้ส่งมา: update จาก computedTotal
            if (!req.TotalAmount.HasValue)
            {
                order.TotalAmount = computedTotal;
                order.UpdatedAt = now;
                //order.UpdatedBy = currentUserId;
            }

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            return new SalesOrderCreateResponse
            {
                Id = order.Id,
                Status = order.Status,
                OrderDate = order.OrderDate,
                LineCount = req.Lines.Count
            };
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // ----------------------------
    // IMPORT EXCEL PREVIEW (เดิม) -> เรียก overload ใหม่
    // ----------------------------
    public Task<SalesOrderImportPreviewResponse> ImportExcelPreviewAsync(IFormFile file, string customerId)
        => ImportExcelPreviewAsync(file, customerId, createOrder: false);

    // ✅ NEW overload: preview + resolve + (optional) create
    public async Task<SalesOrderImportPreviewResponse> ImportExcelPreviewAsync(IFormFile file, string customerId, bool createOrder)
    {
        // 1) ตรวจสอบ customer
        var customer = await _context.Customers
            .AsNoTracking()
            .Where(x => x.Id == customerId)
            .Select(x => new { x.Id, x.Code, x.Name })
            .FirstOrDefaultAsync();

        if (customer == null)
            throw new ArgumentException($"ไม่พบ customerId ในตาราง customers: {customerId}");

        // 2) ตรวจสอบไฟล์
        var ext = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();

        var warnings = new List<string>();
        var allLines = new List<SalesOrderImportLinePreview>();

        if (customerId == "CUS-00009" || customerId == "CUS-00008" || customerId == "CUS-00006")
        {
            if (ext != ".jpg" && ext != ".jpeg" && ext != ".png")
                throw new ArgumentException("รองรับเฉพาะไฟล์รูป .jpg/.jpeg/.png เท่านั้น");
        }
        else if (customerId == "CUS-00007")
        {
            if (ext != ".pdf")
                throw new ArgumentException("รองรับเฉพาะไฟล์ .pdf เท่านั้น");
        }
        else
        {
            // ลูกค้ารายอื่นยังคงเป็น Excel เหมือนเดิม
            if (ext != ".xlsx")
                throw new ArgumentException("รองรับเฉพาะไฟล์ .xlsx เท่านั้น");
        }

        string firstSheetName = "";

        if (customerId == "CUS-00009")
{
    // แม่ศรีเรือน.jpg (ตาราง 4 คอลัมน์: รายการ | ขนาดบรรจุ | หน่วย/แพ็ค | รายการสั่ง)
    var imgLines = ParseMaesriruenPoSheet(file, warnings) ?? new List<SalesOrderImportLinePreview>();
    foreach (var ln in imgLines)
    {
        ln.SourceSheetName = "IMAGE";
        allLines.Add(ln);
    }
    firstSheetName = "IMAGE";
}
else if (customerId == "CUS-00008")
{
    // นีโอ.jpg (ตารางแนว Excel: รายการ | หน่วย | จำนวน...)
    var imgLines = ParseNeoPoSheet(file, warnings) ?? new List<SalesOrderImportLinePreview>();
    foreach (var ln in imgLines)
    {
        ln.SourceSheetName = "IMAGE";
        allLines.Add(ln);
    }
    firstSheetName = "IMAGE";
}
        else if (customerId == "CUS-00007")
        {
            // ต้องมีเมธอดนี้ในไฟล์เดียวกัน:
            // private static List<SalesOrderImportLinePreview> ParseFarmHousePoTHSheet(IFormFile pdfFile, List<string> warnings)
            var pdfLines = ParseFarmHousePoTHSheet(file, warnings) ?? new List<SalesOrderImportLinePreview>();

            foreach (var ln in pdfLines)
            {
                if (ln == null) continue;
                ln.SourceSheetName = "PDF";
                allLines.Add(ln);
            }

            firstSheetName = "PDF";
        }
        else
        {
            // ✅ Excel branch (เดิม)
            using var stream = file.OpenReadStream();
            using var wb = new XLWorkbook(stream);

            if (wb.Worksheets == null || wb.Worksheets.Count == 0)
                throw new InvalidOperationException("ไม่พบ worksheet ในไฟล์");

            // ✅ วนทุกชีท
            foreach (var ws in wb.Worksheets)
            {
                if (ws == null) continue;
                if (ws.Visibility != XLWorksheetVisibility.Visible) continue;
                if (ws.RangeUsed() == null) continue;

                List<SalesOrderImportLinePreview> sheetLines;

                if (customerId == "CUS-00001")
                {
                    sheetLines = ParseSorCustomerSheet(ws, warnings) ?? new List<SalesOrderImportLinePreview>();
                }
                else if (customerId == "CUS-00005")
                {
                    sheetLines = ParseLotusPoTHSheet(ws, warnings) ?? new List<SalesOrderImportLinePreview>();
                }
                else
                {
                    throw new InvalidOperationException(
                        $"customerId={customerId} ยังไม่รองรับการอัพโหลดไฟล์");
                }

                var sheetName = ws.Name ?? "";
                foreach (var ln in sheetLines)
                {
                    if (ln == null) continue;
                    ln.SourceSheetName = sheetName;
                    allLines.Add(ln);
                }
            }

            firstSheetName = wb.Worksheets.FirstOrDefault()?.Name ?? "";
        }

        // ✅ Resolve SKU/UOM + validate
        await ResolveSkuUomForImportLinesAsync(allLines, warnings);

        // (optional) create sales_orders + lines (reuse CreateAsync)
        SalesOrderCreateResponse? created = null;
        int createdLineCount = 0;

        if (createOrder)
        {
            // เอาเฉพาะที่ resolve ได้ครบ + qty > 0
            var creatable = allLines
                .Where(l => l != null
                            && l.ResolveStatus == "OK"
                            && !string.IsNullOrWhiteSpace(l.ProductSkuId)
                            && !string.IsNullOrWhiteSpace(l.UomId)
                            && l.Quantity > 0)
                .ToList();

            if (creatable.Count == 0)
            {
                warnings.Add("createOrder=true แต่ไม่มีรายการที่ resolve OK (ProductSkuId/UomId ครบ และ quantity>0) จึงไม่สร้าง sales_orders");
            }
            else
            {
                var req = new SalesOrderCreateRequest
                {
                    CustomerId = customerId,
                    OrderDate = DateTime.UtcNow,
                    Status = "DRAFT",
                    Lines = creatable.Select(l => new SalesOrderLineCreateRequest
                    {
                        ProductSkuId = l.ProductSkuId!,
                        UomId = l.UomId!,
                        Quantity = l.Quantity,
                        Notes = string.IsNullOrWhiteSpace(l.NoteText) ? l.ItemText : $"{l.ItemText} | {l.NoteText}"
                    }).ToList()
                };

                created = await CreateAsync(req, currentUserId: "system");
                createdLineCount = creatable.Count;
            }
        }

        return new SalesOrderImportPreviewResponse
        {
            CustomerId = customer.Id,
            CustomerCode = customer.Code,
            CustomerName = customer.Name,
            FileName = file.FileName ?? "",
            SheetName = firstSheetName,

            LineCount = allLines.Count,
            Lines = allLines,
            Warnings = warnings,

            Created = createOrder ? (created != null) : null,
            CreatedOrderId = created?.Id,
            CreatedLineCount = createOrder ? createdLineCount : null
        };
    }


    private static List<SalesOrderImportLinePreview> ParseSorCustomerSheet(IXLWorksheet ws, List<string> warnings)
    {
        // Header ที่คาดหวัง: รหัสสินค้า | รายการ | จำนวนการสั่ง/จำนวน | หน่วย | หมายเหตุ (optional)
        var headerRow = FindHeaderRow(ws, new[] { "รหัสสินค้า", "รายการ", "จำนวน", "หน่วย" });
        if (headerRow == 0)
            throw new InvalidOperationException("ไม่พบหัวตาราง (ต้องมี: รหัสสินค้า, รายการ, จำนวน/จำนวนการสั่ง, หน่วย)");

        var colCode = FindColumn(ws, headerRow, new[] { "รหัสสินค้า" }, allowMissing: false);
        var colItem = FindColumn(ws, headerRow, new[] { "รายการ" }, allowMissing: true);
        var colQty = FindColumn(ws, headerRow, new[] { "จำนวนการสั่ง", "จำนวน" }, allowMissing: false);
        var colUom = FindColumn(ws, headerRow, new[] { "หน่วย" }, allowMissing: false);
        var colNote = FindColumn(ws, headerRow, new[] { "หมายเหตุ" }, allowMissing: true);

        if (colCode == 0 || colQty == 0 || colUom == 0)
            throw new InvalidOperationException("หัวตารางไม่ครบ: ต้องมี รหัสสินค้า, จำนวน, หน่วย");

        var result = new List<SalesOrderImportLinePreview>();

        var lastRow = ws.LastRowUsed()?.RowNumber() ?? headerRow;
        for (var r = headerRow + 1; r <= lastRow; r++)
        {
            var rawCode = ws.Cell(r, colCode).GetFormattedString().Trim();
            var rawItem = colItem > 0 ? ws.Cell(r, colItem).GetFormattedString().Trim() : "";
            var rawQty = ws.Cell(r, colQty).GetFormattedString().Trim();
            var rawUom = ws.Cell(r, colUom).GetFormattedString().Trim();
            var rawNote = (colNote > 0) ? ws.Cell(r, colNote).GetFormattedString().Trim() : "";

            // ✅ เน้น "รหัสสินค้า" เป็นหลัก: ถ้าไม่มีรหัส ให้ข้าม
            if (string.IsNullOrWhiteSpace(rawCode))
            {
                if (string.IsNullOrWhiteSpace(rawItem) && string.IsNullOrWhiteSpace(rawQty) && string.IsNullOrWhiteSpace(rawUom))
                    continue;

                warnings.Add($"Row {r}: missing product code (skip)");
                continue;
            }

            // qty: รองรับ "-" หรือว่าง = 0
            var qty = ParseQty(rawQty);
            if (qty <= 0)
            {
                warnings.Add($"Row {r}: quantity is '{rawQty}' -> parsed as {qty}");
            }

            if (string.IsNullOrWhiteSpace(rawUom))
                warnings.Add($"Row {r}: missing UOM");

            result.Add(new SalesOrderImportLinePreview
            {
                RowNo = r,
                ProductCode = rawCode,
                ItemText = rawItem,
                Quantity = qty,
                UomText = rawUom,
                NoteText = rawNote
            });
        }

        return result;
    }

    private static int FindHeaderRow(IXLWorksheet ws, IEnumerable<string> mustContain)
    {
        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
        var lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;

        for (var r = 1; r <= Math.Min(lastRow, 80); r++)
        {
            var rowText = string.Join(" ", Enumerable.Range(1, lastCol)
                .Select(c => (ws.Cell(r, c).GetFormattedString() ?? "").Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x)));

            if (string.IsNullOrWhiteSpace(rowText)) continue;

            var ok = true;
            foreach (var k in mustContain)
            {
                if (!rowText.Contains(k, StringComparison.OrdinalIgnoreCase))
                {
                    ok = false;
                    break;
                }
            }

            if (ok) return r;
        }

        return 0;
    }

    // ✅ FIX: เดิม return 0 เสมอ ทำให้ error เงียบ + parse ผิดได้
    private static int FindColumn(IXLWorksheet ws, int headerRow, IEnumerable<string> headerCandidates, bool allowMissing)
    {
        var lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
        var candidates = headerCandidates.ToList();

        for (var c = 1; c <= lastCol; c++)
        {
            var h = (ws.Cell(headerRow, c).GetFormattedString() ?? "").Trim();
            if (string.IsNullOrWhiteSpace(h)) continue;

            if (candidates.Any(k =>
                string.Equals(h, k, StringComparison.OrdinalIgnoreCase) ||
                h.Contains(k, StringComparison.OrdinalIgnoreCase)))
            {
                return c;
            }
        }

        if (allowMissing) return 0;

        throw new InvalidOperationException(
            $"ไม่พบคอลัมน์ที่จำเป็น: {string.Join(" / ", candidates)} (headerRow={headerRow})");
    }

    private static decimal ParseQty(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return 0m;
        raw = raw.Trim();
        if (raw == "-" || raw == "–") return 0m;

        raw = raw.Replace(",", "");

        if (decimal.TryParse(raw, out var v)) return v;

        var m = Regex.Match(raw, @"[-+]?\d+(\.\d+)?");
        if (m.Success && decimal.TryParse(m.Value, out v)) return v;

        return 0m;
    }

    // ============================
    // NEW: Resolve SKU/UOM helpers
    // ============================

    private static string NormalizeKey(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        return new string(s.Trim().ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
    }

    private static int MatchScore(string codeNorm, string skuNorm)
    {
        if (string.IsNullOrWhiteSpace(codeNorm) || string.IsNullOrWhiteSpace(skuNorm)) return 0;

        // exact
        if (codeNorm == skuNorm) return 1000;

        int score = 0;

        // prefix/contains
        if (skuNorm.StartsWith(codeNorm)) score += 400;
        if (codeNorm.StartsWith(skuNorm)) score += 260;

        if (skuNorm.Contains(codeNorm)) score += 220;
        if (codeNorm.Contains(skuNorm)) score += 160;

        // length ratio bonus (กันคำสั้น ๆ ไป match มั่ว)
        var minLen = Math.Min(codeNorm.Length, skuNorm.Length);
        var maxLen = Math.Max(codeNorm.Length, skuNorm.Length);
        if (minLen <= 2) return 0; // สั้นเกินไป ไม่ให้ match

        // ยิ่งใกล้กันยิ่งดี
        score += (int)(80.0 * minLen / maxLen);

        // token overlap bonus
        var codeTokens = Tokenize(codeNorm);
        var skuTokens = Tokenize(skuNorm);
        if (codeTokens.Count > 0 && skuTokens.Count > 0)
        {
            var overlap = codeTokens.Intersect(skuTokens).Count();
            score += overlap * 60;
        }

        return score;
    }

    private static HashSet<string> Tokenize(string s)
    {
        // แยก token จาก -, _, space และตัวเลข/ตัวอักษร
        // NormalizeKey ของคุณน่าจะตัดสัญลักษณ์อยู่แล้ว แต่เผื่อไว้
        var parts = Regex.Split(s ?? "", @"[^a-zA-Z0-9]+")
            .Select(x => x.Trim())
            .Where(x => x.Length >= 3) // token สั้นเกินไปไม่ช่วย
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return parts;
    }

    private async Task ResolveSkuUomForImportLinesAsync(
    List<SalesOrderImportLinePreview> lines,
    List<string> warnings)
    {
        if (lines == null || lines.Count == 0) return;

        // =========================
        // CONFIG: ปรับความเข้มของ partial match
        // =========================
        const int MIN_MATCH_SCORE = 120;       // ต่ำกว่านี้ = ถือว่าไม่เจอ (กัน match มั่ว)
        const int AMBIGUOUS_GAP = 15;          // ถ้าอันดับ 1-2 ต่างกัน <= gap => ambiguous ไม่เลือก

        // ----------------------------
        // 1) เตรียม master SKU ทั้งหมด (เพื่อทำ partial match)
        //    + pre-normalize เพื่อลด cost
        // ----------------------------
        var allSkus = await _context.ProductSkus
            .AsNoTracking()
            .Select(x => new
            {
                x.Id,
                x.SkuCode,
                x.Name,
                x.UomId,          // ✅ ใช้ uom_id จาก product_skus ตาม requirement
            })
            .ToListAsync();

        var skuMaster = allSkus
            .Where(x => !string.IsNullOrWhiteSpace(x.Id))
            .Select(x => new
            {
                x.Id,
                x.SkuCode,
                x.Name,
                x.UomId,
                SkuNorm = NormalizeKey(x.SkuCode ?? "")
            })
            .ToList();

        // ----------------------------
        // 2) ทำ map productCode -> best matched SKU (partial match แบบมี threshold + ambiguous guard)
        // ----------------------------
        var rawCodes = lines
            .Select(l => l?.ProductCode)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToList()!;

        var codeToSku = new Dictionary<string, (string Id, string SkuCode, MultiLangString Name, string? UomId)>();

        foreach (var code in rawCodes)
        {
            var codeNorm = NormalizeKey(code);

            if (string.IsNullOrWhiteSpace(codeNorm))
                continue;

            // ให้ “เข้ม” โดยคำนวณคะแนนแล้วเลือก
            var scored = skuMaster
                .Select(s => new
                {
                    s.Id,
                    s.SkuCode,
                    s.Name,
                    s.UomId,
                    Score = MatchScore(codeNorm, s.SkuNorm),
                    Len = (s.SkuCode ?? "").Length
                })
                .Where(x => x.Score > 0)
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.Len)
                .Take(5) // เอา top นิดหน่อยพอ เพื่อเช็ค ambiguous
                .ToList();

            if (scored.Count == 0)
                continue;

            var best = scored[0];

            // ✅ threshold กัน match มั่ว
            if (best.Score < MIN_MATCH_SCORE)
                continue;

            // ✅ ถ้าคะแนนอันดับ 2 ใกล้เคียงมาก => ambiguous (ไม่เลือก)
            if (scored.Count > 1)
            {
                var second = scored[1];
                if (second.Score > 0 && (best.Score - second.Score) <= AMBIGUOUS_GAP)
                {
                    // ไม่ใส่ mapping เพื่อบังคับให้ line เป็น SKU_NOT_FOUND/AMBIGUOUS
                    continue;
                }
            }

            codeToSku[code] = (best.Id, best.SkuCode ?? "", best.Name, best.UomId);
        }

        // ----------------------------
        // 3) ใส่ผล SKU ลงในแต่ละ line + ตั้ง ResolveStatus
        //    (สำคัญ: ถ้าไม่เจอ ต้องเคลียร์ค่า sku ทั้งหมดให้ว่างจริง ๆ)
        // ----------------------------
        foreach (var l in lines)
        {
            if (l == null) continue;

            // เคลียร์ค่าทุกครั้ง กันค้างจากรอบก่อน
            l.ProductSkuId = null;
            l.ProductSkuName = null;
            l.MatchedSkuCode = null;

            l.UomId = null;
            l.UomName = null;

            l.ResolveStatus = "OK";

            if (string.IsNullOrWhiteSpace(l.ProductCode))
            {
                l.ResolveStatus = "SKU_NOT_FOUND";
                warnings.Add($"Sheet={l.SourceSheetName} Row {l.RowNo}: productCode ว่าง (skip resolve)");
                continue;
            }

            if (!codeToSku.TryGetValue(l.ProductCode, out var sku))
            {
                l.ResolveStatus = "SKU_NOT_FOUND";
                warnings.Add($"Sheet={l.SourceSheetName} Row {l.RowNo}: ไม่พบ SKU จาก productCode='{l.ProductCode}' (partial match)");
                continue;
            }

            l.ProductSkuId = sku.Id;
            l.MatchedSkuCode = sku.SkuCode;
            l.ProductSkuName = sku.Name;

            // ✅ UOM จะ resolve ต่อจาก product_skus.uom_id ใน step 4
        }

        // ----------------------------
        // 4) Resolve UOM: ใช้ uom_id จาก product_skus แล้ว join uoms เพื่อเอา Name (MultiLangString)
        // ----------------------------
        var resolvedSkuIds = lines
            .Where(l => l != null && l.ResolveStatus == "OK" && !string.IsNullOrWhiteSpace(l.ProductSkuId))
            .Select(l => l.ProductSkuId!)
            .Distinct()
            .ToList();

        if (resolvedSkuIds.Count == 0) return;

        // ดึง uom_id + uom.name แบบ bulk
        var skuToUom = await _context.ProductSkus
            .AsNoTracking()
            .Where(x => resolvedSkuIds.Contains(x.Id))
            .Select(x => new
            {
                x.Id,
                x.UomId,
                UomName = x.Uom != null ? x.Uom.Name : null
            })
            .ToDictionaryAsync(x => x.Id, x => new { x.UomId, x.UomName });

        foreach (var l in lines.Where(x => x != null && x.ResolveStatus == "OK"))
        {
            if (string.IsNullOrWhiteSpace(l.ProductSkuId))
            {
                l.ResolveStatus = "SKU_NOT_FOUND";
                warnings.Add($"Sheet={l.SourceSheetName} Row {l.RowNo}: ProductSkuId ว่างหลัง resolve (unexpected)");
                continue;
            }

            if (!skuToUom.TryGetValue(l.ProductSkuId!, out var u) || string.IsNullOrWhiteSpace(u.UomId))
            {
                l.ResolveStatus = "SKU_UOM_NOT_FOUND";
                warnings.Add($"Sheet={l.SourceSheetName} Row {l.RowNo}: ไม่พบ uom_id ใน product_skus สำหรับ ProductSkuId={l.ProductSkuId}");
                continue;
            }

            l.UomId = u.UomId;
            l.UomName = u.UomName;
        }
    }
    private static List<SalesOrderImportLinePreview> ParseLotusPoTHSheet(IXLWorksheet ws, List<string> warnings)
    {
        // Lotus POTH format
        // Header ที่คาดหวัง: SKU | รายละเอียดของสินค้า | หน่วยวัด | จำนวนที่ยืนยัน
        var headerRow = FindHeaderRow(ws, new[] { "SKU", "รายละเอียดของสินค้า", "หน่วยวัด", "จำนวนที่ยืนยัน" });
        if (headerRow == 0)
            throw new InvalidOperationException("ไม่พบหัวตารางของ Lotus (ต้องมี: SKU, รายละเอียดของสินค้า, หน่วยวัด, จำนวนที่ยืนยัน)");

        var colSku = FindColumn(ws, headerRow, new[] { "SKU" }, allowMissing: false);
        var colDesc = FindColumn(ws, headerRow, new[] { "รายละเอียดของสินค้า" }, allowMissing: true);
        var colUom = FindColumn(ws, headerRow, new[] { "หน่วยวัด", "หน่วย" }, allowMissing: false);
        var colConfirmQty = FindColumn(ws, headerRow, new[] { "จำนวนที่ยืนยัน" }, allowMissing: false);

        if (colSku == 0 || colUom == 0 || colConfirmQty == 0)
            throw new InvalidOperationException("หัวตาราง Lotus ไม่ครบ: ต้องมี SKU, หน่วยวัด/หน่วย, จำนวนที่ยืนยัน");

        var result = new List<SalesOrderImportLinePreview>();

        var lastRow = ws.LastRowUsed()?.RowNumber() ?? headerRow;
        for (var r = headerRow + 1; r <= lastRow; r++)
        {
            // SKU อาจเป็นตัวเลขใน Excel แต่ GetFormattedString จะออกมาเป็น string ได้ดี
            var rawSku = ws.Cell(r, colSku).GetFormattedString().Trim();
            var rawDesc = colDesc > 0 ? ws.Cell(r, colDesc).GetFormattedString().Trim() : "";
            var rawUom = ws.Cell(r, colUom).GetFormattedString().Trim();
            var rawQty = ws.Cell(r, colConfirmQty).GetFormattedString().Trim();

            // stop/skip เงื่อนไขแถวว่าง
            if (string.IsNullOrWhiteSpace(rawSku))
            {
                if (string.IsNullOrWhiteSpace(rawDesc) && string.IsNullOrWhiteSpace(rawUom) && string.IsNullOrWhiteSpace(rawQty))
                    continue;

                warnings.Add($"Row {r}: missing SKU (skip)");
                continue;
            }

            var qty = ParseQty(rawQty);
            if (qty <= 0)
            {
                warnings.Add($"Row {r}: confirmQty is '{rawQty}' -> parsed as {qty}");
            }

            if (string.IsNullOrWhiteSpace(rawUom))
                warnings.Add($"Row {r}: missing UOM");

            result.Add(new SalesOrderImportLinePreview
            {
                RowNo = r,

                // ให้ใช้ field เดิมเพื่อให้ ResolveSkuUomForImportLinesAsync ทำงานต่อได้
                ProductCode = rawSku,
                ItemText = rawDesc,

                // จำนวนที่ “ยืนยัน” เท่านั้น
                Quantity = qty,
                UomText = rawUom,

                // ถ้าอยากเก็บข้อมูลเพิ่มค่อยต่อยอดภายหลัง
                // NoteText = ""
            });
        }

        return result;
    }
    private static List<SalesOrderImportLinePreview> ParseFarmHousePoTHSheet(
    IFormFile pdfFile,
    List<string> warnings)
    {
        if (pdfFile == null || pdfFile.Length == 0)
            throw new ArgumentException("PDF file is empty");

        // 1) Read PDF text
        var sb = new System.Text.StringBuilder();
        using (var stream = pdfFile.OpenReadStream())
        using (var doc = UglyToad.PdfPig.PdfDocument.Open(stream))
        {
            foreach (var page in doc.GetPages())
                sb.AppendLine(page.Text);
        }

        // 2) Normalize lines (remove NBSP + normalize spaces)
        static string Clean(string s)
        {
            if (s == null) return "";
            s = s.Replace('\u00A0', ' ');           // NBSP -> space
            s = s.Replace("\r", "");
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\s+", " ").Trim();
            return s;
        }

        var rawLines = sb.ToString()
            .Split('\n')
            .Select(Clean)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToList();

        // 3) Find header (allow split header by scanning window)
        int headerIndex = -1;
        for (int i = 0; i < rawLines.Count; i++)
        {
            // รวม 2 บรรทัดติดกัน เผื่อ header แตกบรรทัด
            var joined = rawLines[i];
            if (i + 1 < rawLines.Count) joined += " " + rawLines[i + 1];

            if (joined.Contains("รหัสสินค้า") &&
                joined.Contains("รายการ") &&
                joined.Contains("หน่วย") &&
                joined.Contains("ปริมาณ"))
            {
                headerIndex = i;
                break;
            }
        }

        if (headerIndex < 0)
            throw new InvalidOperationException("ไม่พบหัวตารางใน PDF (ต้องมีคำว่า รหัสสินค้า, รายการ, หน่วย, ปริมาณ)");

        // 4) Merge wrapped item lines
        // ถ้าบรรทัดเริ่มด้วยเลขรหัสสินค้า แต่ยังไม่มี qty ให้ต่อบรรทัดถัดไป
        bool LooksLikeItemStart(string line) =>
            System.Text.RegularExpressions.Regex.IsMatch(line, @"^\s*\d{6,}\b");

        bool HasQty(string line) =>
            System.Text.RegularExpressions.Regex.IsMatch(line, @"\b[\d,]+(?:\.\d+)?\b");

        var merged = new List<string>();
        for (int i = headerIndex + 1; i < rawLines.Count; i++)
        {
            var line = rawLines[i];

            // stop conditions
            if (line.StartsWith("ราคาสินค้า") ||
                line.StartsWith("ภาษีมูลค่าเพิ่ม") ||
                line.StartsWith("จำนวนเงินรวมทั้งสิ้น") ||
                line.StartsWith("B2B SYSTEM") ||
                line.StartsWith("**"))
                break;

            if (!LooksLikeItemStart(line))
            {
                // ข้ามบรรทัดประเภท “ผลิต ...”, “Stock : ...” ฯลฯ
                continue;
            }

            // รวมหลายบรรทัดจนกว่าเจอข้อมูลครบ (โดยเฉพาะเคสหน่วย/ปริมาณไปอยู่อีกบรรทัด)
            var combined = line;
            int j = i;
            while (j + 1 < rawLines.Count)
            {
                // ถ้าบรรทัดถัดไปเป็นรายการใหม่ (เริ่มด้วยรหัสสินค้า) ให้หยุด
                if (LooksLikeItemStart(rawLines[j + 1])) break;

                // ถ้า combined ยังไม่เห็น qty หรือยังไม่มีหน่วย/ปริมาณพอ ให้ต่อ
                if (!HasQty(combined) || !(combined.Contains("กิโลกรัม") || combined.Contains("กรัม") || combined.Contains("กก")))
                {
                    combined += " " + rawLines[j + 1];
                    j++;
                    continue;
                }

                // ถ้าเหมือนครบแล้วก็หยุด
                break;
            }

            merged.Add(Clean(combined));
            i = j; // ข้ามบรรทัดที่ถูกนำมาต่อแล้ว
        }

        // 5) Parse merged lines
        var rx = new System.Text.RegularExpressions.Regex(
            @"^\s*(?<code>\d{6,})\s+(?<item>.+?)\s+(?<date>\d{2}/\d{2}/\d{4})\s+(?<unit>\S+)\s+(?<qty>[\d,]+(?:\.\d+)?)\b",
            System.Text.RegularExpressions.RegexOptions.Compiled);

        var result = new List<SalesOrderImportLinePreview>();
        int rowNo = 1;

        foreach (var line in merged)
        {
            var m = rx.Match(line);
            if (!m.Success)
            {
                warnings.Add($"PDF line parse failed: '{line}'");
                continue;
            }

            var code = m.Groups["code"].Value.Trim();
            var item = m.Groups["item"].Value.Trim();
            var unit = m.Groups["unit"].Value.Trim();
            var qtyRaw = m.Groups["qty"].Value.Trim();
            var qty = ParseQty(qtyRaw);

            result.Add(new SalesOrderImportLinePreview
            {
                RowNo = rowNo++,
                ProductCode = code,
                ItemText = item,
                UomText = unit,
                Quantity = qty,
                NoteText = "",
                ResolveStatus = "OK"
            });
        }

        if (result.Count == 0)
            warnings.Add("ไม่พบรายการสินค้าใน PDF หลังหัวตาราง");

        return result;
    }
// =====================================================================================
// IMAGE parsers (CUS-00009 = แม่ศรีเรือน.jpg, CUS-00008 = นีโอ.jpg)
//
// เป้าหมาย: อ่าน “ตารางภาษาไทย” แบบฟรี ด้วย PaddleOCR (ONNX) ผ่าน RapidOCR ใน .NET
// แนวทางนี้เป็นแบบ "No-OpenCV / No-Tesseract" เพื่อให้รันใน Docker (Rocky Linux) ได้ง่ายขึ้น
//
// ⚠️ ต้องมี NuGet:
//   - SkiaSharp
//   - RapidOcrNet (หรือไลบรารี RapidOCR ที่คุณใช้จริง)
//
// หมายเหตุ:
//   โค้ดเรียก RapidOCR ถูกทำให้ "ทนต่อความต่างของ API" ด้วย reflection
// =====================================================================================

private sealed class OcrWord
{
    public string Text { get; init; } = "";
    public float X1 { get; init; }
    public float Y1 { get; init; }
    public float X2 { get; init; }
    public float Y2 { get; init; }
    public float Cx => (X1 + X2) / 2f;
    public float Cy => (Y1 + Y2) / 2f;
}

private static string Norm(string s)
{
    if (string.IsNullOrWhiteSpace(s)) return "";
    s = s.Trim();
    s = s.Replace("\r", " ").Replace("\n", " ");
    s = Regex.Replace(s, @"\s+", " ").Trim();

    // normalize OCR mistakes for numbers
    s = s.Replace("O", "0").Replace("o", "0").Replace("l", "1").Replace("I", "1");

    return s;
}

private static string NormKey(string s)
{
    // ใช้สำหรับ match หัวตาราง: ตัดช่องว่าง/สัญลักษณ์ออก
    s = Norm(s);
    s = Regex.Replace(s, @"[^0-9A-Za-zก-๙]+", "");
    return s;
}

private static decimal ParseQtySafeImage(string s)
{
    if (string.IsNullOrWhiteSpace(s)) return 0m;
    s = Norm(s).Replace(",", "");

    var m = Regex.Match(s, @"[\d]+(\.[\d]+)?");
    if (!m.Success) return 0m;

    if (decimal.TryParse(m.Value, System.Globalization.NumberStyles.Any,
        System.Globalization.CultureInfo.InvariantCulture, out var v))
        return v;

    return 0m;
}

private static SKBitmap DecodeToBitmap(IFormFile imageFile)
{
    using var stream = imageFile.OpenReadStream();
    var bmp = SKBitmap.Decode(stream);
    if (bmp == null)
        throw new InvalidOperationException("Cannot decode image (SKBitmap.Decode returned null)");
    return bmp;
}

private static List<OcrWord> RunRapidOcr(SKBitmap bmp, List<string> warnings)
{
    try
    {
        // 1) Find RapidOCR engine type
        Type? engineType =
            Type.GetType("RapidOcrNet.RapidOcr, RapidOcrNet", throwOnError: false) ??
            Type.GetType("RapidOcrNet.RapidOcr, RapidOcr", throwOnError: false);

        if (engineType == null)
        {
            engineType = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("RapidOcrNet.RapidOcr", throwOnError: false))
                .FirstOrDefault(t => t != null);
        }

        if (engineType == null)
        {
            warnings.Add("RapidOCR engine type not found. Please ensure RapidOcrNet is referenced.");
            return new List<OcrWord>();
        }

        var engine = Activator.CreateInstance(engineType);
        if (engine == null)
        {
            warnings.Add("RapidOCR engine instance creation failed.");
            return new List<OcrWord>();
        }

        // 2) Find a callable method (Detect/Ocr/Run/Recognize/Predict)
        var methods = engineType.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        var candidates = new[] { "Detect", "Ocr", "Run", "Recognize", "Predict" };

        System.Reflection.MethodInfo? mi = methods.FirstOrDefault(m =>
        {
            if (!candidates.Any(c => string.Equals(m.Name, c, StringComparison.OrdinalIgnoreCase)))
                return false;

            var ps = m.GetParameters();
            if (ps.Length != 1) return false;

            var p0 = ps[0].ParameterType;
            return p0 == typeof(SKBitmap) ||
                   p0.FullName == "SkiaSharp.SKBitmap" ||
                   p0 == typeof(byte[]);
        });

        if (mi == null)
        {
            mi = methods.FirstOrDefault(m =>
            {
                var ps = m.GetParameters();
                if (ps.Length != 1) return false;
                var p0 = ps[0].ParameterType;
                return p0 == typeof(SKBitmap) || p0.FullName == "SkiaSharp.SKBitmap" || p0 == typeof(byte[]);
            });
        }

        if (mi == null)
        {
            warnings.Add($"RapidOCR engine found ({engineType.FullName}) but no suitable method was found.");
            return new List<OcrWord>();
        }

        // 3) Call OCR
        object? resultObj;
        var pType = mi.GetParameters()[0].ParameterType;

        if (pType == typeof(byte[]))
        {
            using var img = SKImage.FromBitmap(bmp);
            using var data = img.Encode(SKEncodedImageFormat.Png, 100);
            resultObj = mi.Invoke(engine, new object?[] { data.ToArray() });
        }
        else
        {
            resultObj = mi.Invoke(engine, new object?[] { bmp });
        }

        return ExtractWordsFromRapidOcrResult(resultObj, warnings);
    }
    catch (Exception ex)
    {
        warnings.Add($"RapidOCR failed: {ex.GetType().Name}: {ex.Message}");
        return new List<OcrWord>();
    }
}

private static List<OcrWord> ExtractWordsFromRapidOcrResult(object? resultObj, List<string> warnings)
{
    var outWords = new List<OcrWord>();
    if (resultObj == null) return outWords;

    static object? GetProp(object o, params string[] names)
    {
        var t = o.GetType();
        foreach (var n in names)
        {
            var p = t.GetProperty(n);
            if (p != null) return p.GetValue(o);
        }
        return null;
    }

    static string? GetStringProp(object o, params string[] names)
    {
        var v = GetProp(o, names);
        return v?.ToString();
    }

    static IEnumerable<object> AsEnumerable(object? o)
    {
        if (o == null) yield break;
        if (o is string) yield break;

        if (o is System.Collections.IEnumerable e)
        {
            foreach (var it in e)
                if (it != null) yield return it;
            yield break;
        }

        yield return o;
    }

    object? container =
        GetProp(resultObj, "Results", "Result", "Boxes", "Lines", "Texts") ??
        resultObj;

    foreach (var item in AsEnumerable(container))
    {
        var text = GetStringProp(item, "Text", "Str", "Value", "Content") ?? "";
        text = Norm(text);
        if (string.IsNullOrWhiteSpace(text)) continue;

        object? ptsObj = GetProp(item, "BoxPoints", "Points", "Box", "Polygon", "Rect", "Bounds", "BoundingBox");

        float x1 = 0, y1 = 0, x2 = 0, y2 = 0;

        if (ptsObj != null)
        {
            // Rect-like
            var px = GetProp(ptsObj, "X");
            var py = GetProp(ptsObj, "Y");
            var pw = GetProp(ptsObj, "Width", "W");
            var ph = GetProp(ptsObj, "Height", "H");

            if (px != null && py != null && pw != null && ph != null &&
                float.TryParse(px.ToString(), out var rx) &&
                float.TryParse(py.ToString(), out var ry) &&
                float.TryParse(pw.ToString(), out var rw) &&
                float.TryParse(ph.ToString(), out var rh))
            {
                x1 = rx; y1 = ry; x2 = rx + rw; y2 = ry + rh;
            }
            else
            {
                // Points enumerable
                var pts = new List<(float x, float y)>();

                foreach (var p in AsEnumerable(ptsObj))
                {
                    var vx = GetProp(p, "X");
                    var vy = GetProp(p, "Y");
                    if (vx != null && vy != null &&
                        float.TryParse(vx.ToString(), out var fx) &&
                        float.TryParse(vy.ToString(), out var fy))
                    {
                        pts.Add((fx, fy));
                        continue;
                    }

                    if (p is System.Collections.IEnumerable pe && p is not string)
                    {
                        var arr = new List<float>();
                        foreach (var n in pe)
                        {
                            if (n == null) continue;
                            if (float.TryParse(n.ToString(), out var fn)) arr.Add(fn);
                        }
                        if (arr.Count >= 2) pts.Add((arr[0], arr[1]));
                    }
                }

                if (pts.Count > 0)
                {
                    x1 = pts.Min(t => t.x);
                    y1 = pts.Min(t => t.y);
                    x2 = pts.Max(t => t.x);
                    y2 = pts.Max(t => t.y);
                }
            }
        }

        outWords.Add(new OcrWord { Text = text, X1 = x1, Y1 = y1, X2 = x2, Y2 = y2 });
    }

    if (outWords.Count == 0)
        warnings.Add("RapidOCR returned 0 words (or could not extract text/boxes).");

    return outWords;
}

private static List<List<OcrWord>> ClusterRowsByY(IEnumerable<OcrWord> words, float yThreshold)
{
    var sorted = words.OrderBy(w => w.Cy).ToList();
    var rows = new List<List<OcrWord>>();
    var current = new List<OcrWord>();

    foreach (var w in sorted)
    {
        if (current.Count == 0)
        {
            current.Add(w);
            continue;
        }

        var cy = current.Average(x => x.Cy);
        if (Math.Abs(w.Cy - cy) <= yThreshold)
        {
            current.Add(w);
        }
        else
        {
            rows.Add(current.OrderBy(x => x.Cx).ToList());
            current = new List<OcrWord> { w };
        }
    }

    if (current.Count > 0)
        rows.Add(current.OrderBy(x => x.Cx).ToList());

    return rows;
}

private static bool TryFindHeaderY(List<OcrWord> words, string[] headerKeys, out float headerY)
{
    headerY = 0;

    var keys = headerKeys.Select(NormKey).Where(k => !string.IsNullOrWhiteSpace(k)).ToArray();
    if (keys.Length == 0) return false;

    var hits = words
        .Where(w =>
        {
            var k = NormKey(w.Text);
            return keys.Any(key => k.Contains(key, StringComparison.OrdinalIgnoreCase));
        })
        .ToList();

    if (hits.Count == 0) return false;

    var ys = hits.Select(h => h.Cy).OrderBy(y => y).ToList();
    headerY = ys[ys.Count / 2];
    return true;
}

private static bool TryFindColumnXs(List<OcrWord> words, float headerY, string[] headerKeys, out Dictionary<string, float> colX)
{
    colX = new Dictionary<string, float>();
    foreach (var rawKey in headerKeys)
    {
        var key = NormKey(rawKey);
        if (string.IsNullOrWhiteSpace(key)) continue;

        var cand = words
            .Where(w => Math.Abs(w.Cy - headerY) <= 35)
            .Select(w => new { w, k = NormKey(w.Text) })
            .Where(x => !string.IsNullOrWhiteSpace(x.k) && x.k.Contains(key, StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => Math.Abs(x.w.Cy - headerY))
            .ThenBy(x => x.w.Cx)
            .FirstOrDefault();

        if (cand != null)
            colX[rawKey] = cand.w.Cx;
    }
    return colX.Count > 0;
}

private static string JoinText(IEnumerable<OcrWord> ws)
    => Norm(string.Join(" ", ws.Select(x => x.Text)));

private static string FindBestTokenForQty(string s)
{
    if (string.IsNullOrWhiteSpace(s)) return "";
    var m = Regex.Match(Norm(s).Replace(",", ""), @"[\d]+(\.[\d]+)?");
    return m.Success ? m.Value : "";
}

private List<SalesOrderImportLinePreview> ParseMaesriruenPoSheet(IFormFile imageFile, List<string> warnings)
{
    // แม่ศรีเรือน: รายการ | ขนาดบรรจุ | หน่วย/แพ็ค | รายการสั่ง
    var headerKeys = new[] { "รายการ", "ขนาดบรรจุ", "หน่วย/แพ็ค", "รายการสั่ง" };

    using var bmp = DecodeToBitmap(imageFile);
    var words = RunRapidOcr(bmp, warnings);

    if (!TryFindHeaderY(words, headerKeys, out var headerY))
    {
        warnings.Add("ไม่พบหัวตาราง (แม่ศรีเรือน): ต้องมีคำว่า รายการ, ขนาดบรรจุ, หน่วย/แพ็ค, รายการสั่ง");
        return new List<SalesOrderImportLinePreview>();
    }

    if (!TryFindColumnXs(words, headerY, headerKeys, out var colX))
    {
        warnings.Add("ไม่พบตำแหน่งคอลัมน์จากหัวตาราง (แม่ศรีเรือน)");
        return new List<SalesOrderImportLinePreview>();
    }

    var orderedCols = colX.OrderBy(kv => kv.Value).Select(kv => kv.Key).ToList();
    var xs = orderedCols.Select(c => colX[c]).ToList();

    var bounds = new List<float> { float.NegativeInfinity };
    for (int i = 0; i < xs.Count - 1; i++)
        bounds.Add((xs[i] + xs[i + 1]) / 2f);
    bounds.Add(float.PositiveInfinity);

    var bodyWords = words.Where(w => w.Cy > headerY + 20).ToList();
    var rowGroups = ClusterRowsByY(bodyWords, yThreshold: 22);

    var result = new List<SalesOrderImportLinePreview>();
    int rowNo = 1;

    foreach (var row in rowGroups)
    {
        var colText = new Dictionary<string, string>();
        for (int ci = 0; ci < orderedCols.Count; ci++)
        {
            var left = bounds[ci];
            var right = bounds[ci + 1];
            var ws = row.Where(w => w.Cx >= left && w.Cx < right).ToList();
            colText[orderedCols[ci]] = JoinText(ws);
        }

        var item = colText.GetValueOrDefault("รายการ", "");
        var pack = colText.GetValueOrDefault("ขนาดบรรจุ", "");
        var unit = colText.GetValueOrDefault("หน่วย/แพ็ค", "");
        var qtyRaw = colText.GetValueOrDefault("รายการสั่ง", "");

        if (string.IsNullOrWhiteSpace(item) && string.IsNullOrWhiteSpace(qtyRaw))
            continue;

        var qtyToken = FindBestTokenForQty(qtyRaw);
        var qty = ParseQtySafeImage(qtyToken);

        if (qty <= 0)
            warnings.Add($"Maesriruen: qty parse failed item='{item}' qtyRaw='{qtyRaw}'");

        result.Add(new SalesOrderImportLinePreview
        {
            RowNo = rowNo++,
            ProductCode = item,
            ItemText = item,
            UomText = unit,
            Quantity = qty,
            NoteText = string.IsNullOrWhiteSpace(pack) ? "" : $"ขนาดบรรจุ={pack} {unit}",
            ResolveStatus = "OK"
        });
    }

    if (result.Count == 0)
        warnings.Add("ไม่พบข้อมูลรายการสินค้าในภาพ (แม่ศรีเรือน) หลังหัวตาราง");

    return result;
}

private List<SalesOrderImportLinePreview> ParseNeoPoSheet(IFormFile imageFile, List<string> warnings)
{
    // นีโอ: ตารางแนว Excel (อย่างน้อยต้องมี รายการ | หน่วย | จำนวน...)
    var headerKeys = new[] { "รายการ", "หน่วย", "จำนวน" };

    using var bmp = DecodeToBitmap(imageFile);
    var words = RunRapidOcr(bmp, warnings);

    if (!TryFindHeaderY(words, headerKeys, out var headerY))
    {
        warnings.Add("ไม่พบหัวตาราง (นีโอ): ต้องมีคำว่า รายการ, หน่วย, จำนวน");
        return new List<SalesOrderImportLinePreview>();
    }

    if (!TryFindColumnXs(words, headerY, headerKeys, out var colX))
    {
        warnings.Add("ไม่พบตำแหน่งคอลัมน์จากหัวตาราง (นีโอ)");
        return new List<SalesOrderImportLinePreview>();
    }

    var needed = new[] { "รายการ", "หน่วย", "จำนวน" }
        .Where(k => colX.ContainsKey(k))
        .OrderBy(k => colX[k])
        .ToList();

    if (needed.Count < 2)
    {
        warnings.Add("นีโอ: ไม่พบคอลัมน์เพียงพอ (ต้องอย่างน้อย รายการ + หน่วย และควรมี จำนวน)");
        return new List<SalesOrderImportLinePreview>();
    }

    var xs = needed.Select(k => colX[k]).ToList();
    var bounds = new List<float> { float.NegativeInfinity };
    for (int i = 0; i < xs.Count - 1; i++)
        bounds.Add((xs[i] + xs[i + 1]) / 2f);
    bounds.Add(float.PositiveInfinity);

    var bodyWords = words.Where(w => w.Cy > headerY + 20).ToList();
    var rowGroups = ClusterRowsByY(bodyWords, yThreshold: 22);

    var result = new List<SalesOrderImportLinePreview>();
    int rowNo = 1;

    foreach (var row in rowGroups)
    {
        string item = "";
        string unit = "";
        string qtyRaw = "";

        for (int ci = 0; ci < needed.Count; ci++)
        {
            var left = bounds[ci];
            var right = bounds[ci + 1];
            var ws = row.Where(w => w.Cx >= left && w.Cx < right).ToList();
            var text = JoinText(ws);

            var col = needed[ci];
            if (col == "รายการ") item = text;
            else if (col == "หน่วย") unit = text;
            else if (col == "จำนวน") qtyRaw = text;
        }

        if (string.IsNullOrWhiteSpace(item))
            continue;

        var qtyToken = FindBestTokenForQty(qtyRaw);
        var qty = ParseQtySafeImage(qtyToken);

        // fallback: ถ้าไม่เจอ qty ในคอลัมน์จำนวน ลองหาเลขตัวแรกในทั้งแถว
        if (qty <= 0)
        {
            var allNums = row
                .Select(w => FindBestTokenForQty(w.Text))
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(ParseQtySafeImage)
                .Where(v => v > 0)
                .ToList();

            if (allNums.Count > 0)
                qty = allNums[0];
        }

        if (qty <= 0)
            warnings.Add($"Neo: qty parse failed item='{item}' qtyRaw='{qtyRaw}'");

        result.Add(new SalesOrderImportLinePreview
        {
            RowNo = rowNo++,
            ProductCode = item,
            ItemText = item,
            UomText = unit,
            Quantity = qty,
            NoteText = "",
            ResolveStatus = "OK"
        });
    }

    if (result.Count == 0)
        warnings.Add("ไม่พบข้อมูลรายการสินค้าในภาพ (นีโอ) หลังหัวตาราง");

    return result;
}


}
