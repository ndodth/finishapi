# Stock Move Integration Documentation

## Overview
เพิ่มการบันทึก Stock Move เมื่อมีการเบิกวัตถุดิบและเมื่อผลิตสำเร็จ เพื่อติดตามการเคลื่อนไหวของสต็อกในระบบ

## Changes Made

### 1. Material Requisition - เบิกวัตถุดิบเพื่อผลิต
**File**: `/backend/PCF.API/Modules/MaterialRequisition/Services/MaterialRequisitionService.cs`

เมื่อมีการเบิกวัตถุดิบ (Material Requisition) ระบบจะ:
- หักจำนวนสต็อกจาก `StockLot`
- **สร้าง `StockMove` record** โดยใช้ `MoveTypeId = "1"`

#### StockMove Properties:
```csharp
{
    MoveTypeId = "1",                    // เบิกวัตถุดิบเพื่อผลิต
    Direction = "OUT",                    // จ่ายออก
    ProductSkuId = lineDto.ProductSkuId, // รหัสสินค้า
    StockLotId = lineDto.StockLotId,    // Lot ที่เบิก
    FromWarehouseId = stockLot.WarehouseId, // คลังต้นทาง
    ToWarehouseId = null,                // ไม่มีคลังปลายทาง
    Quantity = lineDto.Quantity,         // จำนวนที่เบิก
    UnitCost = stockLot.UnitCost,       // ต้นทุนต่อหน่วย
    UomId = lineDto.UomId,              // หน่วยนับ
    MoveDate = dto.RequisitionDate,     // วันที่เบิก
    ReferenceType = "MATERIAL_REQUISITION",
    ReferenceId = requisition.Id,       // อ้างอิง Material Requisition ID
}
```

### 2. Production Batch - ผลิตสำเร็จ
**File**: `/backend/PCF.API/Modules/ProductionBatch/Services/ProductionBatchService.cs`

เมื่อมีการบันทึกการผลิต (Production Batch) ระบบจะ:
- บันทึกข้อมูล Production Batch
- **สร้าง `StockMove` record** โดยใช้ `MoveTypeId = "2"`

#### StockMove Properties:
```csharp
{
    MoveTypeId = "2",                    // รับเข้าจากการผลิต
    Direction = "IN",                     // รับเข้า
    ProductSkuId = productionOrder.ProductSkuId, // สินค้าที่ผลิตได้
    StockLotId = null,                   // ยังไม่มี Lot (ต้องสร้างภายหลัง)
    FromWarehouseId = null,              // ไม่มีคลังต้นทาง
    ToWarehouseId = null,                // TODO: ระบุคลังที่รับเข้า
    Quantity = dto.GoodQuantity,         // จำนวนที่ผ่าน QC
    UnitCost = null,                     // TODO: คำนวณต้นทุนการผลิต
    UomId = productionOrder.UomId,      // หน่วยนับ
    MoveDate = dto.ProductionDate,      // วันที่ผลิต
    ReferenceType = "PRODUCTION_BATCH",
    ReferenceId = batch.Id,             // อ้างอิง Production Batch ID
}
```

### 3. Master Data - Stock Move Types
**File**: `/dbscript/INSERT_MASTER_DATA_STOCK_MOVE_TYPES.sql`

สร้าง SQL script สำหรับ insert master data ของ Stock Move Types:

| ID | Code | Name (TH) | Name (EN) | Direction | Description |
|----|------|-----------|-----------|-----------|-------------|
| 1 | MATERIAL_ISSUE | เบิกวัตถุดิบเพื่อผลิต | Material Issue for Production | OUT | Material requisition for production order |
| 2 | PRODUCTION_RECEIPT | รับเข้าจากการผลิต | Production Receipt | IN | Goods receipt from production batch |
| 3 | PURCHASE_RECEIPT | รับเข้าจากการจัดซื้อ | Purchase Receipt | IN | Goods receipt from purchase order |
| 4 | SALES_DELIVERY | จ่ายออกเพื่อขาย | Sales Delivery | OUT | Goods issue for sales order delivery |
| 5 | STOCK_TRANSFER | โอนย้ายสินค้า | Stock Transfer | TRANSFER | Transfer stock between warehouses |
| 6 | STOCK_ADJUSTMENT | ปรับปรุงสต็อก | Stock Adjustment | ADJUSTMENT | Stock quantity adjustment |

## Database Migration

ต้องรัน SQL script เพื่อ insert master data:

```bash
cd /Users/ndod/Documents/GitHub/pcf/dbscript
psql -U your_username -d your_database -f INSERT_MASTER_DATA_STOCK_MOVE_TYPES.sql
```

## Flow Diagram

### Material Requisition Flow:
```
1. User เบิกวัตถุดิบในหน้า IssueGoods
   ↓
2. MaterialRequisitionService.CreateAsync()
   ↓
3. หัก StockLot.Quantity
   ↓
4. สร้าง StockMove (MoveTypeId="1")
   ↓
5. SaveChanges + Commit Transaction
```

### Production Flow:
```
1. User บันทึกการผลิตในหน้า Produce-to-Pack
   ↓
2. ProductionBatchService.CreateAsync()
   ↓
3. สร้าง ProductionBatch
   ↓
4. สร้าง StockMove (MoveTypeId="2")
   ↓
5. อัพเดท ProductionOrder.Status
   ↓
6. SaveChanges + Commit Transaction
```

## TODO Items

### Production Receipt (MoveTypeId="2"):
1. **StockLot Creation**: ต้องสร้าง StockLot ใหม่สำหรับสินค้าที่ผลิตได้
2. **Warehouse Assignment**: ระบุ `ToWarehouseId` ว่าจะรับเข้าคลังไหน
3. **Unit Cost Calculation**: คำนวณต้นทุนการผลิต (รวม material + labor + overhead)
4. **StockLot Reference**: อัพเดท `StockMove.StockLotId` หลังสร้าง Lot แล้ว

### Additional Features:
1. **Stock Move Query API**: สร้าง API สำหรับดูประวัติการเคลื่อนไหวของสต็อก
2. **Stock Balance Report**: รายงานสต็อกคงเหลือจาก StockMove
3. **Cost Tracking**: ติดตาม cost flow ผ่าน StockMove

## Testing

### Test Cases:

1. **เบิกวัตถุดิบ (Material Issue)**:
   - เบิกจาก StockLot ที่มีจำนวนเพียงพอ
   - ตรวจสอบว่า StockMove ถูกสร้างถูกต้อง
   - ตรวจสอบว่า StockLot.Quantity ถูกหัก
   - ตรวจสอบ MoveTypeId = "1"

2. **บันทึกการผลิต (Production Receipt)**:
   - ผลิตสินค้าจำนวน X ชิ้น
   - ตรวจสอบว่า StockMove ถูกสร้างถูกต้อง
   - ตรวจสอบว่า Quantity = GoodQuantity
   - ตรวจสอบ MoveTypeId = "2"

3. **Transaction Rollback**:
   - ทดสอบ error case ต่างๆ
   - ตรวจสอบว่า StockMove ไม่ถูกสร้างถ้ามี error

## Related Files

### Backend:
- `/backend/PCF.API/Models/StockMove.cs` - Model definition
- `/backend/PCF.API/Models/StockMoveType.cs` - Move type definition
- `/backend/PCF.API/Modules/MaterialRequisition/Services/MaterialRequisitionService.cs` - Material issue
- `/backend/PCF.API/Modules/ProductionBatch/Services/ProductionBatchService.cs` - Production receipt

### Database:
- `/dbscript/INSERT_MASTER_DATA_STOCK_MOVE_TYPES.sql` - Master data

### Frontend:
- `/project_pak/app/[locale]/IssuseGoods/page.tsx` - Material issue UI
- `/project_pak/app/[locale]/produce-to-pack/page.tsx` - Production UI

## Notes

- ใช้ Transaction เพื่อให้แน่ใจว่าข้อมูลสมบูรณ์
- StockMove เป็น audit trail ไม่ควรลบหรือแก้ไข
- ใช้ ReferenceType + ReferenceId เพื่อ track ย้อนกลับ
- Direction ช่วยในการทำรายงาน (IN/OUT/TRANSFER/ADJUSTMENT)
