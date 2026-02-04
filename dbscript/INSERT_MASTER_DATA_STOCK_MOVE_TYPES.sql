-- ============================================
-- INSERT Master Data for Stock Move Types
-- วันที่: 15/12/2025
-- ============================================

-- INSERT Stock Move Types
-- ============================================
INSERT INTO stock_move_types (id, code, name, description, direction, active, created_at, created_by)
VALUES 
    -- MoveTypeId = "1" สำหรับการเบิกวัตถุดิบเพื่อผลิต
    (
        '1', 
        'MATERIAL_ISSUE', 
        '{"th":"เบิกวัตถุดิบเพื่อผลิต","en":"Material Issue for Production"}',
        'Material requisition for production order',
        'OUT',
        TRUE,
        CURRENT_TIMESTAMP,
        'SYSTEM'
    ),
    
    -- MoveTypeId = "2" สำหรับการรับเข้าจากการผลิต
    (
        '2', 
        'PRODUCTION_RECEIPT', 
        '{"th":"รับเข้าจากการผลิต","en":"Production Receipt"}',
        'Goods receipt from production batch',
        'IN',
        TRUE,
        CURRENT_TIMESTAMP,
        'SYSTEM'
    ),
    
    -- เพิ่ม Move Types อื่นๆ ที่อาจจะใช้ในอนาคต
    (
        '3', 
        'PURCHASE_RECEIPT', 
        '{"th":"รับเข้าจากการจัดซื้อ","en":"Purchase Receipt"}',
        'Goods receipt from purchase order',
        'IN',
        TRUE,
        CURRENT_TIMESTAMP,
        'SYSTEM'
    ),
    
    (
        '4', 
        'SALES_DELIVERY', 
        '{"th":"จ่ายออกเพื่อขาย","en":"Sales Delivery"}',
        'Goods issue for sales order delivery',
        'OUT',
        TRUE,
        CURRENT_TIMESTAMP,
        'SYSTEM'
    ),
    
    (
        '5', 
        'STOCK_TRANSFER', 
        '{"th":"โอนย้ายสินค้า","en":"Stock Transfer"}',
        'Transfer stock between warehouses',
        'TRANSFER',
        TRUE,
        CURRENT_TIMESTAMP,
        'SYSTEM'
    ),
    
    (
        '6', 
        'STOCK_ADJUSTMENT', 
        '{"th":"ปรับปรุงสต็อก","en":"Stock Adjustment"}',
        'Stock quantity adjustment',
        'ADJUSTMENT',
        TRUE,
        CURRENT_TIMESTAMP,
        'SYSTEM'
    )
ON CONFLICT (id) DO NOTHING;
