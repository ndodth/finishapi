-- EXTENSIONS
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- TYPES
DO $$
BEGIN
  IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'stock_move_type') THEN
    CREATE TYPE stock_move_type AS ENUM ('IN','OUT','ADJ','TRN');
  END IF;
END$$;

-- MASTER DATA
-- CREATE TABLE location (
--   id              varchar(64) NOT NULL,
--   code            varchar(64) NOT NULL,
--   name            varchar(256) NOT NULL,
--   description     text,
--   tz              varchar(64) NOT NULL DEFAULT 'Asia/Bangkok',
--   lat             numeric(18,6),
--   lng             numeric(18,6),
--   active          boolean NOT NULL DEFAULT true,
--   created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
--   updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
--   CONSTRAINT location_pk PRIMARY KEY (id),
--   CONSTRAINT location_code_uq UNIQUE (code)
-- );

CREATE TABLE uom (
  id              varchar(64) NOT NULL,
  code            varchar(32) NOT NULL,  -- kg, pc, pack, set, ear
  name            varchar(128) NOT NULL,
  created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT uom_pk PRIMARY KEY (id),
  CONSTRAINT uom_code_uq UNIQUE (code)
);

CREATE TABLE product (
  id              varchar(64) NOT NULL,
  code            varchar(64) NOT NULL,  -- VE5104xxx...
  sku_code        varchar(64),
  bar_code        varchar(64),
  name            varchar(256) NOT NULL,
  description     text,
  base_uom_id     varchar(64) NOT NULL,
  active          boolean NOT NULL DEFAULT true,
  created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT product_pk PRIMARY KEY (id),
  CONSTRAINT product_code_uq UNIQUE (code),
  CONSTRAINT product_base_uom_id_uom_fk FOREIGN KEY (base_uom_id) REFERENCES uom(id)
);

-- mapping conversion ต่อสินค้า (เพราะน้ำหนัก/ชิ้นต่างกัน)
CREATE TABLE product_uom (
  id              varchar(64) NOT NULL,
  product_id      varchar(64) NOT NULL,
  uom_id          varchar(64) NOT NULL,
  ratio_to_base   numeric(18,6) NOT NULL,   -- 1 uom = ? base_uom (kg ส่วนใหญ่)
  effective_from  timestamptz NOT NULL,
  effective_to    timestamptz,
  is_default_sell boolean NOT NULL DEFAULT false,
  note            text,
  created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT product_uom_pk PRIMARY KEY (id),
  CONSTRAINT product_uom_product_id_fk FOREIGN KEY (product_id) REFERENCES product(id) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT product_uom_id_uom_fk FOREIGN KEY (uom_id) REFERENCES uom(id),
  CONSTRAINT product_uom_uq UNIQUE (product_id, uom_id, effective_from),
  CONSTRAINT product_uom_default_sell_uq UNIQUE (product_id, is_default_sell),
  CONSTRAINT product_uom_ratio CHECK (ratio_to_base > 0)
);

CREATE TABLE customer (
  id              varchar(64) NOT NULL,
  code            varchar(32) NOT NULL,   -- ย่อ: L, FA, TN, ...
  name            varchar(256) NOT NULL,
  active          boolean NOT NULL DEFAULT true,
  created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT customer_pk PRIMARY KEY (id),
  CONSTRAINT customer_code_uq UNIQUE (code)
);

CREATE TABLE supplier (
  id              varchar(64) NOT NULL,
  code            varchar(64) NOT NULL,
  name            varchar(256) NOT NULL,
  active          boolean NOT NULL DEFAULT true,
  created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT supplier_pk PRIMARY KEY (id),
  CONSTRAINT supplier_code_uq UNIQUE (code)
);

CREATE TABLE price_list (
  id              varchar(64) NOT NULL,
  name            varchar(128) NOT NULL,
  type            varchar(16) NOT NULL,
  currency        varchar(8) NOT NULL DEFAULT 'THB',
  active          boolean NOT NULL DEFAULT true,
  created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT price_list_pk PRIMARY KEY (id)
);

CREATE TABLE product_price (
  id              varchar(64) NOT NULL,
  price_list_id   varchar(64) NOT NULL,
  product_id      varchar(64) NOT NULL,
  uom_id          varchar(64) NOT NULL,
  price           numeric(18,4) NOT NULL,
  start_date      timestamptz NOT NULL,
  end_date        timestamptz,
  created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT product_price_pk PRIMARY KEY (id),
  CONSTRAINT product_price_price_list_id_fk FOREIGN KEY (price_list_id) REFERENCES price_list(id) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT product_price_product_id_fk FOREIGN KEY (product_id) REFERENCES product(id) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT product_price_uom_id_fk FOREIGN KEY (uom_id) REFERENCES uom(id),
  CONSTRAINT product_price_uq UNIQUE (price_list_id, product_id, uom_id, start_date),
  CONSTRAINT product_price_price CHECK (price >= 0)
);

-- รอบส่ง 1/2/3 + เวลาเริ่มรอบ
-- CREATE TABLE delivery_round (
--   id              varchar(64) NOT NULL,
--   round_date      timestamptz NOT NULL,
--   round_no        int NOT NULL DEFAULT 1,
--   start_time      timestamptz NOT NULL,
--   status          varchar(32) NOT NULL DEFAULT 'OPEN',
--   created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
--   updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
--   CONSTRAINT delivery_round_pk PRIMARY KEY (id),
--   CONSTRAINT round_uq UNIQUE (round_date, round_no),
--   CONSTRAINT round_no_cc CHECK (round_no IN (1,2,3)),
--   CONSTRAINT start_time_cc CHECK (start_time > round_date),
--   CONSTRAINT status_cc CHECK (status IN ('OPEN','CLOSED'))
-- );

-- SALES
CREATE TABLE sales_order (
  id              varchar(64) NOT NULL,
  order_date      timestamptz NOT NULL,
  status          varchar(32) NOT NULL DEFAULT 'DRAFT',
  remark          text,
  created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT sales_order_pk PRIMARY KEY (id),
  CONSTRAINT status_cc CHECK (status IN ('DRAFT','CONFIRMED','CANCELLED','CLOSED'))
);

CREATE TABLE sales_order_line (
  id              varchar(64) NOT NULL,
  order_id        varchar(64) NOT NULL,
  customer_id     varchar(64) NOT NULL,
  product_id      varchar(64) NOT NULL,
  qty             numeric(18,3) NOT NULL,   -- ตาม UoM ของบรรทัด
  uom_id          varchar(64) NOT NULL,
  price           numeric(18,4),
  line_total      numeric(18,2),
  need_date       timestamptz NOT NULL,
  round_no        int,
  created_at      timestamptz NOT NULL DEFAULT now(),
  updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT sales_order_line_pk PRIMARY KEY (id),
  CONSTRAINT sales_order_line_order_id_fk FOREIGN KEY (order_id) REFERENCES sales_order(id) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT sales_order_line_customer_id_fk FOREIGN KEY (customer_id) REFERENCES customer(id),
  CONSTRAINT sales_order_line_product_id_fk FOREIGN KEY (product_id) REFERENCES product(id),
  CONSTRAINT sales_order_line_uom_id_fk FOREIGN KEY (uom_id) REFERENCES uom(id),
  CONSTRAINT sales_order_line_uq UNIQUE (order_id, customer_id, product_id, need_date, round_id)
);
CREATE INDEX sol_01_idx ON sales_order_line (customer_id, product_id, need_date, round_id);

-- PURCHASE
CREATE TABLE purchase_order (
  id              varchar(64) NOT NULL,
  supplier_id     varchar(64) NOT NULL,
  order_date      timestamptz NOT NULL,
  expected_date   timestamptz,
  expected_round  int NOT NULL DEFAULT 1,
  status          varchar(32) NOT NULL DEFAULT 'CONFIRMED',
  created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT purchase_order_pk PRIMARY KEY (id),
  CONSTRAINT purchase_order_supplier_id_fk FOREIGN KEY (supplier_id) REFERENCES supplier(id),
  CONSTRAINT status_cc CHECK (status IN ('CONFIRMED','CANCELLED','CLOSED','DRAFT','RECEIVED'))
);

CREATE TABLE purchase_order_line (
  id              varchar(64) NOT NULL,
  po_id           varchar(64) NOT NULL,
  product_id      varchar(64) NOT NULL,
  qty             numeric(18,3) NOT NULL,
  uom_id          varchar(64) NOT NULL,
  unit_cost       numeric(18,4) NOT NULL,
  line_cost       numeric(18,2),
  created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT purchase_order_line_pk PRIMARY KEY (id),
  CONSTRAINT purchase_order_line_po_id_fk FOREIGN KEY (po_id) REFERENCES purchase_order(id) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT purchase_order_line_product_id_fk FOREIGN KEY (product_id) REFERENCES product(id),
  CONSTRAINT purchase_order_line_uom_id_fk FOREIGN KEY (uom_id) REFERENCES uom(id),
  CONSTRAINT purchase_order_line_uq UNIQUE (po_id, product_id)
);

-- INVENTORY
CREATE TABLE warehouse (
  id              varchar(64) NOT NULL,
  code            varchar(32) NOT NULL,
  name            varchar(128) NOT NULL,
  tz              varchar(64) NOT NULL DEFAULT 'Asia/Bangkok',
  lat             numeric(18,6),
  lng             numeric(18,6),
  created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT warehouse_pk PRIMARY KEY (id),
  CONSTRAINT warehouse_code_uq UNIQUE (code)
);

CREATE TABLE stock_lot (
  id              varchar(64) NOT NULL,
  product_id      varchar(64) NOT NULL,
  warehouse_id    varchar(64) NOT NULL,
  lot_no          bigint,
  lot_code        varchar(64),
  received_date   timestamptz NOT NULL,
  uom_id          varchar(64) NOT NULL,       -- หน่วยที่รับเข้ามาเดิม (อ้างอิง)
  qty_on_hand     numeric(18,3) NOT NULL DEFAULT 0,           -- เก็บเป็นหน่วยฐานของสินค้า (kg ส่วนใหญ่)
  unit_cost       numeric(18,4),                              -- ต้นทุนต่อหน่วยฐาน
  created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT stock_lot_pk PRIMARY KEY (id),
  CONSTRAINT stock_lot_product_id_fk FOREIGN KEY (product_id) REFERENCES product(id),
  CONSTRAINT stock_lot_warehouse_id_fk FOREIGN KEY (warehouse_id) REFERENCES warehouse(id),
  CONSTRAINT stock_lot_uom_id_fk FOREIGN KEY (uom_id) REFERENCES uom(id)
);
CREATE INDEX stock_lot_01_idx ON stock_lot (product_id, warehouse_id, received_date);

CREATE TABLE stock_move (
  id              varchar(64) NOT NULL,
  product_id      varchar(64) NOT NULL,
  warehouse_id    varchar(64) NOT NULL,
  lot_id          varchar(64),
  move_type       stock_move_type NOT NULL,
  ref_table       varchar(64),      -- 'PO','ALLOC','ADJ'
  ref_id          varchar(64),      -- 'PO ID','ALLOC ID','ADJ ID'
  qty_base        numeric(18,3) NOT NULL,   -- หน่วยฐาน (kg) เสมอ (+/-)
  unit_cost       numeric(18,4),
  move_time       timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
  round_no        int,
  created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT stock_move_pk PRIMARY KEY (id),
  CONSTRAINT stock_move_product_id_fk FOREIGN KEY (product_id) REFERENCES product(id),
  CONSTRAINT stock_move_warehouse_id_fk FOREIGN KEY (warehouse_id) REFERENCES warehouse(id),
  CONSTRAINT stock_move_lot_id_fk FOREIGN KEY (lot_id) REFERENCES stock_lot(id)
);
CREATE INDEX stock_move_01_idx ON stock_move (product_id, warehouse_id, move_time);

-- Allocation ต่อรอบ/ลูกค้า/สินค้า
CREATE TABLE allocation (
  id              varchar(64) NOT NULL,
  customer_id     varchar(64) NOT NULL,
  product_id      varchar(64) NOT NULL,
  round_no        int NOT NULL,
  qty_base        numeric(18,3) NOT NULL,   -- kg หลังคูณอัตราแล้ว
  created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT allocation_pk PRIMARY KEY (id),
  CONSTRAINT allocation_customer_id_fk FOREIGN KEY (customer_id) REFERENCES customer(id),
  CONSTRAINT allocation_product_id_fk FOREIGN KEY (product_id) REFERENCES product(id),
  CONSTRAINT allocation_uq UNIQUE (customer_id, product_id, round_no),
  CONSTRAINT allocation_ratio CHECK (qty_base > 0)
);

-- Optional: ราคาเฉพาะลูกค้า
CREATE TABLE customer_price_list (
  id              varchar(64) NOT NULL,
  customer_id     varchar(64) NOT NULL,
  price_list_id   varchar(64) NOT NULL,
  active          boolean NOT NULL DEFAULT true,
  created_at      timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      timestamptz DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT customer_price_list_pk PRIMARY KEY (id),
  CONSTRAINT customer_price_list_customer_id_fk FOREIGN KEY (customer_id) REFERENCES customer(id),
  CONSTRAINT customer_price_list_price_list_id_fk FOREIGN KEY (price_list_id) REFERENCES price_list(id),
  CONSTRAINT customer_price_list_uq UNIQUE (customer_id, price_list_id)
);
