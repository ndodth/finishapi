# UOM Conversion Test Examples

## Test Scenario: Box to Kg Conversion

### Setup Data

1. **ProductSku**: Product ID = "product-001"
2. **UOM Configuration**:
   ```sql
   -- Base UOM (kg)
   INSERT INTO product_sku_uoms (id, product_sku_id, uom_id, ratio_to_base, is_base_uom, effective_from)
   VALUES ('psu-001-kg', 'product-001', 'uom-kg', 1.0, true, '2024-01-01');
   
   -- Secondary UOM (box) - 1 box = 3 kg
   INSERT INTO product_sku_uoms (id, product_sku_id, uom_id, ratio_to_base, is_base_uom, effective_from)
   VALUES ('psu-001-box', 'product-001', 'uom-box', 3.0, false, '2024-01-01');
   ```

3. **BOM Configuration**:
   ```sql
   -- BOM requires 2 boxes of product-001
   INSERT INTO bom_lines (id, bom_id, material_id, uom_id, quantity)
   VALUES ('bl-001', 'bom-001', 'product-001', 'uom-box', 2.0);
   ```

4. **StockLot in Warehouse** (available in kg):
   ```sql
   INSERT INTO stock_lots (id, product_sku_id, uom_id, quantity, warehouse_id)
   VALUES ('sl-001', 'product-001', 'uom-kg', 10.0, 'wh-001');
   ```

### Expected Behavior

When creating Material Requisition:

1. **BOM Requirement**: 2 boxes
2. **Conversion**: 2 boxes × 3 kg/box = 6 kg
3. **Stock Deduction**: StockLot quantity: 10 kg → 4 kg (after deducting 6 kg)
4. **StockMove Record**: 
   - Quantity: 6 (converted amount)
   - UOM: kg (StockLot UOM)
   - Notes: "Converted from 2 uom-box to 6 uom-kg"

## API Testing

### 1. Get Material Requisition Suggestions
```http
GET /api/materialrequisition/suggest?bomId=bom-001&productionQuantity=1&warehouseId=wh-001

Expected Response:
{
  "success": true,
  "data": [
    {
      "bomLineId": "bl-001",
      "materialId": "product-001", 
      "requiredUomId": "uom-box",
      "requiredQuantity": 2.0,
      "recommendation": {
        "stockLotId": "sl-001",
        "requiredUomId": "uom-box",
        "requiredQuantity": 2.0,
        "stockLotUomId": "uom-kg",
        "availableQuantity": 10.0,
        "convertedQuantity": 6.0,
        "isExactUomMatch": false,
        "canSupplyRequired": true,
        "conversionRatio": 3.0
      },
      "hasSufficientStock": true
    }
  ]
}
```

### 2. Get StockLot Recommendation
```http
GET /api/materialrequisition/stocklot-recommendation?productSkuId=product-001&requiredUomId=uom-box&requiredQuantity=2&warehouseId=wh-001

Expected Response:
{
  "success": true,
  "data": {
    "stockLotId": "sl-001",
    "requiredUomId": "uom-box",
    "requiredQuantity": 2.0,
    "stockLotUomId": "uom-kg",
    "availableQuantity": 10.0,
    "convertedQuantity": 6.0,
    "isExactUomMatch": false,
    "canSupplyRequired": true,
    "conversionRatio": 3.0
  }
}
```

### 3. Create Material Requisition with UOM Conversion
```http
POST /api/materialrequisition

Request Body:
{
  "productionOrderId": "po-001",
  "requisitionDate": "2024-12-16T00:00:00Z",
  "requestedBy": "user-001",
  "notes": "Material requisition with UOM conversion",
  "lines": [
    {
      "productSkuId": "product-001",
      "uomId": "uom-box",  // BOM UOM
      "quantity": 2.0,     // BOM quantity
      "stockLotId": "sl-001" // StockLot with kg UOM
    }
  ]
}

Expected Behavior:
- System will convert 2 boxes to 6 kg
- Deduct 6 kg from StockLot sl-001
- Create StockMove with quantity=6, uomId=uom-kg
- StockLot quantity: 10 → 4 kg
```

## Error Cases

### 1. Insufficient Stock After Conversion
```
BOM requires: 5 boxes (= 15 kg)
StockLot has: 10 kg
Error: "Insufficient stock in lot sl-001. Available: 10 kg, Required: 15 kg (Original: 5 uom-box)"
```

### 2. UOM Conversion Not Available
```
BOM UOM: pieces
StockLot UOM: kg
No conversion defined between pieces and kg
Error: "Cannot convert UOM from uom-pieces to uom-kg for Product SKU product-001"
```

### 3. Multiple StockLots with Different UOMs
The system will automatically select the best StockLot based on:
1. Exact UOM match (preferred)
2. Availability after conversion
3. Warehouse preference

## Database Changes Verification

After creating Material Requisition, check these tables:

```sql
-- Check StockLot quantity reduction
SELECT id, product_sku_id, uom_id, quantity, updated_at 
FROM stock_lots WHERE id = 'sl-001';

-- Check StockMove record with converted quantity
SELECT id, product_sku_id, uom_id, quantity, notes, reference_type, reference_id
FROM stock_moves 
WHERE reference_type = 'MATERIAL_REQUISITION'
ORDER BY created_at DESC LIMIT 1;

-- Check Material Requisition Line
SELECT id, product_sku_id, uom_id, quantity, stock_lot_id
FROM material_requisition_lines
ORDER BY created_at DESC LIMIT 1;
```

Expected Results:
- StockLot quantity reduced by converted amount (6 kg)
- StockMove shows converted quantity and UOM
- Material Requisition Line shows original BOM quantity and UOM