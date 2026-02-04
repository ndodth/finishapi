using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCF.API.Migrations
{
    /// <inheritdoc />
    public partial class InitData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                                 INSERT INTO public.key_config (key_table,key_column,key_table_column_fk,prefix_table,prefix_column,prefix_column_ref,prefix,suffix,separator,key_format,run_size,reset_by,active,created_at,updated_at) VALUES
                                 ('users','id',NULL,NULL,NULL,NULL,'USR',NULL,'-','{PREFIX}{SEPARATOR}{YEAR}{MONTH}{SEPARATOR}{RUNNO}',4,'month',true,'2025-10-15 21:29:18.543','2025-10-15 21:29:18.543'),
                                 ('roles','id',NULL,NULL,NULL,NULL,'ROL',NULL,'-','{PREFIX}{SEPARATOR}{RUNNO}',3,'none',true,'2025-10-15 21:29:18.549','2025-10-15 21:29:18.549'),
                                 ('permissions','id',NULL,NULL,NULL,NULL,'PER',NULL,'-','{PREFIX}{SEPARATOR}{RUNNO}',3,'none',true,'2025-10-15 21:29:18.550','2025-10-15 21:29:18.550'),
                                 ('audit_logs','id',NULL,NULL,NULL,NULL,'AUD',NULL,'-','{PREFIX}{SEPARATOR}{YEAR}{MONTH}{DAY}{SEPARATOR}{RUNNO}',5,'day',true,'2025-10-15 21:29:18.551','2025-10-20 02:50:25.243'),
                                 ('login_history','id',NULL,NULL,NULL,NULL,'LOG',NULL,'-','{PREFIX}{SEPARATOR}{YEAR}{MONTH}{DAY}{SEPARATOR}{RUNNO}',5,'day',true,'2025-10-15 21:29:18.551','2025-10-20 02:50:25.248'),
                                 ('refresh_tokens','id',NULL,NULL,NULL,NULL,'RTK',NULL,'-','{PREFIX}{SEPARATOR}{YEAR}{MONTH}{DAY}{SEPARATOR}{RUNNO}',5,'day',true,'2025-10-15 21:29:18.552','2025-10-20 02:50:25.249'),
                                 ('login_sessions','id',NULL,NULL,NULL,NULL,'LGS',NULL,'-','{PREFIX}{SEPARATOR}{YEAR}{MONTH}{DAY}{SEPARATOR}{RUNNO}',5,'day',true,'2025-10-14 13:30:44.015','2025-10-20 02:54:17.574'),
                                 ('supplier','id',NULL,NULL,NULL,NULL,'SUP',NULL,'-',NULL,6,'none',true,'2025-10-21 13:33:31.990','2025-10-21 13:33:31.990'),
                                 ('product','id',NULL,NULL,NULL,NULL,'PRD',NULL,'-',NULL,6,'none',true,'2025-10-21 15:31:24.515','2025-10-21 15:31:24.515'),
                                 ('uom','id',NULL,NULL,NULL,NULL,'UOM',NULL,'-',NULL,5,'none',true,'2025-10-21 15:31:24.515','2025-10-21 15:31:24.515');
                                 """);

            migrationBuilder.Sql("""
                                 INSERT INTO public.key_config_child (parent_table,child_table,parent_key_column,child_key_column,child_parent_key_column,runno_size,separator,status_column,allowed_statuses,cleanup_statuses,active,created_at,updated_at) VALUES
                                 ('users','user_roles','id','id','user_id',3,'-','active','{true}','{false}',true,'2025-10-15 21:29:34.864','2025-10-15 21:29:34.864'),
                                 ('users','user_permissions','id','id','user_id',3,'-','active','{true}','{false}',true,'2025-10-15 21:29:34.866','2025-10-15 21:29:34.866'),
                                 ('roles','role_permissions','id','id','role_id',3,'-','active','{true}','{false}',true,'2025-10-15 21:29:34.867','2025-10-15 21:29:34.867'),
                                 ('supplier','supplier_products','id','id','supplier_id',4,'-','active','{true}','{false}',true,'2025-10-21 13:33:31.990','2025-10-21 13:33:31.990');
                                 """);

            migrationBuilder.Sql("""
                                 INSERT INTO public.permissions (id,resource,"action",description,created_at,active) VALUES
                                 	 ('PER-001','User','create','สามารถสร้างผู้ใช้งานใหม่','2025-10-15 21:29:45.317',true),
                                 	 ('PER-002','User','read','สามารถดูข้อมูลผู้ใช้งาน','2025-10-15 21:29:45.320',true),
                                 	 ('PER-003','User','update','สามารถแก้ไขข้อมูลผู้ใช้งาน','2025-10-15 21:29:45.320',true),
                                 	 ('PER-004','User','delete','สามารถลบผู้ใช้งาน','2025-10-15 21:29:45.321',true),
                                 	 ('PER-005','Role','create','สามารถสร้าง Role ใหม่','2025-10-15 21:29:45.322',true),
                                 	 ('PER-006','Role','read','สามารถดูข้อมูล Role','2025-10-15 21:29:45.322',true),
                                 	 ('PER-007','Role','update','สามารถแก้ไขข้อมูล Role','2025-10-15 21:29:45.323',true),
                                 	 ('PER-008','Role','delete','สามารถลบ Role','2025-10-15 21:29:45.323',true),
                                 	 ('PER-009','Permission','create','สามารถสร้าง Permission ใหม่','2025-10-15 21:29:45.324',true),
                                 	 ('PER-010','Permission','read','สามารถดูข้อมูล Permission','2025-10-15 21:29:45.324',true);
                                 INSERT INTO public.permissions (id,resource,"action",description,created_at,active) VALUES
                                 	 ('PER-011','AuditLog','read','สามารถดูบันทึกการตรวจสอบ','2025-10-15 21:29:45.325',true),
                                 	 ('PER-012','AuditLog','delete','สามารถลบบันทึกการตรวจสอบ','2025-10-15 21:29:45.325',true),
                                 	 ('PER-013','suppliers','create','สร้าง Supplier ใหม่','2025-10-21 13:33:31.990',true),
                                 	 ('PER-014','suppliers','read','ดูข้อมูล Supplier','2025-10-21 13:33:31.990',true),
                                 	 ('PER-015','suppliers','update','แก้ไขข้อมูล Supplier','2025-10-21 13:33:31.990',true),
                                 	 ('PER-016','suppliers','delete','ลบ Supplier','2025-10-21 13:33:31.990',true),
                                 	 ('PER-017','suppliers','manage','จัดการ Supplier ทั้งหมด','2025-10-21 13:33:31.990',true),
                                 	 ('PER-018','supplier_products','create','เพิ่มสินค้าให้ Supplier','2025-10-21 13:33:31.990',true),
                                 	 ('PER-019','supplier_products','read','ดูความสัมพันธ์ระหว่าง Supplier กับสินค้า','2025-10-21 13:33:31.990',true),
                                 	 ('PER-020','supplier_products','update','แก้ไขความสัมพันธ์ระหว่าง Supplier กับสินค้า','2025-10-21 13:33:31.990',true);
                                 INSERT INTO public.permissions (id,resource,"action",description,created_at,active) VALUES
                                 	 ('PER-021','supplier_products','delete','ลบสินค้าออกจาก Supplier','2025-10-21 13:33:31.990',true),
                                 	 ('PER-022','supplier_products','manage','จัดการความสัมพันธ์ระหว่าง Supplier กับสินค้าทั้งหมด','2025-10-21 13:33:31.990',true),
                                 	 ('PER-023','supplier_products','set_preferred','กำหนด Supplier ที่ต้องการสำหรับสินค้า','2025-10-21 13:33:31.990',true);
                                 """);
            
            migrationBuilder.Sql("""
                                 INSERT INTO public.roles (id,name,display_name,description,system_role,created_at,updated_at,created_by,updated_by,active) VALUES
                                 ('ROL-001','SuperAdmin','Super Administrator','ผู้ดูแลระบบสูงสุด มีสิทธิ์เข้าถึงทุกฟังก์ชัน',true,'2025-10-21 13:43:56.392','2025-10-21 13:43:56.392',NULL,NULL,true),
                                 ('ROL-002','Admin','Administrator','ผู้ดูแลระบบ มีสิทธิ์จัดการระบบส่วนใหญ่',true,'2025-10-21 13:43:56.392','2025-10-21 13:43:56.392',NULL,NULL,true),
                                 ('ROL-003','Manager','Manager','ผู้จัดการ มีสิทธิ์จัดการข้อมูล Supplier และการจัดซื้อ',true,'2025-10-21 13:43:56.392','2025-10-21 13:43:56.392',NULL,NULL,true),
                                 ('ROL-004','Purchaser','Purchaser','พนักงานจัดซื้อ มีสิทธิ์ดูข้อมูลและสร้าง Purchase Order',true,'2025-10-21 13:43:56.392','2025-10-21 13:43:56.392',NULL,NULL,true),
                                 ('ROL-005','User','User','ผู้ใช้งานทั่วไป',false,'2025-10-21 13:43:56.392','2025-10-21 13:43:56.392',NULL,NULL,true);
                                 """);
            
            migrationBuilder.Sql("""
                                 INSERT INTO public.role_permissions (id,role_id,permission_id,granted_at,granted_by) VALUES
                                 	 ('ROL-001-001','ROL-001','PER-013','2025-10-21 13:44:22.362',NULL),
                                 	 ('ROL-001-002','ROL-001','PER-014','2025-10-21 13:44:22.362',NULL),
                                 	 ('ROL-001-003','ROL-001','PER-015','2025-10-21 13:44:22.362',NULL),
                                 	 ('ROL-001-004','ROL-001','PER-016','2025-10-21 13:44:22.362',NULL),
                                 	 ('ROL-001-005','ROL-001','PER-017','2025-10-21 13:44:22.362',NULL),
                                 	 ('ROL-001-006','ROL-001','PER-018','2025-10-21 13:44:22.362',NULL),
                                 	 ('ROL-001-007','ROL-001','PER-019','2025-10-21 13:44:22.362',NULL),
                                 	 ('ROL-001-008','ROL-001','PER-020','2025-10-21 13:44:22.362',NULL),
                                 	 ('ROL-001-009','ROL-001','PER-021','2025-10-21 13:44:22.362',NULL),
                                 	 ('ROL-001-010','ROL-001','PER-022','2025-10-21 13:44:22.362',NULL);
                                 INSERT INTO public.role_permissions (id,role_id,permission_id,granted_at,granted_by) VALUES
                                 	 ('ROL-001-011','ROL-001','PER-023','2025-10-21 13:44:22.362',NULL),
                                 	 ('ROL-002-001','ROL-002','PER-013','2025-10-21 13:44:22.370',NULL),
                                 	 ('ROL-002-002','ROL-002','PER-014','2025-10-21 13:44:22.370',NULL),
                                 	 ('ROL-002-003','ROL-002','PER-015','2025-10-21 13:44:22.370',NULL),
                                 	 ('ROL-002-004','ROL-002','PER-016','2025-10-21 13:44:22.370',NULL),
                                 	 ('ROL-002-005','ROL-002','PER-017','2025-10-21 13:44:22.370',NULL),
                                 	 ('ROL-002-006','ROL-002','PER-018','2025-10-21 13:44:22.370',NULL),
                                 	 ('ROL-002-007','ROL-002','PER-019','2025-10-21 13:44:22.370',NULL),
                                 	 ('ROL-002-008','ROL-002','PER-020','2025-10-21 13:44:22.370',NULL),
                                 	 ('ROL-002-009','ROL-002','PER-021','2025-10-21 13:44:22.370',NULL);
                                 INSERT INTO public.role_permissions (id,role_id,permission_id,granted_at,granted_by) VALUES
                                 	 ('ROL-002-010','ROL-002','PER-022','2025-10-21 13:44:22.370',NULL),
                                 	 ('ROL-002-011','ROL-002','PER-023','2025-10-21 13:44:22.370',NULL),
                                 	 ('ROL-003-001','ROL-003','PER-013','2025-10-21 13:44:22.371',NULL),
                                 	 ('ROL-003-002','ROL-003','PER-014','2025-10-21 13:44:22.371',NULL),
                                 	 ('ROL-003-003','ROL-003','PER-015','2025-10-21 13:44:22.371',NULL),
                                 	 ('ROL-003-004','ROL-003','PER-016','2025-10-21 13:44:22.371',NULL),
                                 	 ('ROL-003-005','ROL-003','PER-017','2025-10-21 13:44:22.371',NULL),
                                 	 ('ROL-003-006','ROL-003','PER-018','2025-10-21 13:44:22.371',NULL),
                                 	 ('ROL-003-007','ROL-003','PER-019','2025-10-21 13:44:22.371',NULL),
                                 	 ('ROL-003-008','ROL-003','PER-020','2025-10-21 13:44:22.371',NULL);
                                 INSERT INTO public.role_permissions (id,role_id,permission_id,granted_at,granted_by) VALUES
                                 	 ('ROL-003-009','ROL-003','PER-021','2025-10-21 13:44:22.371',NULL),
                                 	 ('ROL-003-010','ROL-003','PER-022','2025-10-21 13:44:22.371',NULL),
                                 	 ('ROL-003-011','ROL-003','PER-023','2025-10-21 13:44:22.371',NULL),
                                 	 ('ROL-004-001','ROL-004','PER-014','2025-10-21 13:44:22.373',NULL),
                                 	 ('ROL-004-002','ROL-004','PER-019','2025-10-21 13:44:22.373',NULL);
                                 """);

            migrationBuilder.Sql("""
                                 INSERT INTO public.uom (id,code,name,created_at,updated_at) VALUES
                                 ('UOM-00001','kg','กิโลกรัม','2025-09-30 16:21:14.740','2025-09-30 16:21:14.740'),
                                 ('UOM-00002','pc','ชิ้น/ลูก','2025-09-30 16:21:14.740','2025-09-30 16:21:14.740'),
                                 ('UOM-00003','pack','แพ็ค','2025-09-30 16:21:14.740','2025-09-30 16:21:14.740'),
                                 ('UOM-00004','set','ชุด','2025-09-30 16:21:14.740','2025-09-30 16:21:14.740'),
                                 ('UOM-00005','ear','ฝัก','2025-09-30 16:21:14.740','2025-09-30 16:21:14.740'),
                                 ('UOM-00006','roll','โรล','2025-09-30 16:21:14.740','2025-09-30 16:21:14.740'),
                                 ('UOM-00007','box','กล่อง','2025-09-30 16:21:14.740','2025-09-30 16:21:14.740');
                                 """);
            
            migrationBuilder.Sql("""
                                 INSERT INTO public.users (id,username,email,password_hash,first_name,last_name,phone,active,email_verified,email_verification_token,email_verification_expires_at,password_reset_token,password_reset_expires_at,last_login_at,failed_login_attempts,locked_until,created_at,updated_at,created_by,updated_by,theme_preference) VALUES
                                 ('USR-2025100001','admin','admin@procurefresh.com','$2a$12$Q8OXUEAKEC5IpOPi4lc5NeIFVIa/8lBsnDvLNnKmktiXZVra2BGn6','Admin','System',NULL,true,true,NULL,NULL,NULL,NULL,'2025-11-04 12:08:14.829',0,NULL,'2025-10-15 21:30:09.136','2025-11-04 12:08:15.108',NULL,NULL,'gojo');
                                 """);
            
            migrationBuilder.Sql("""
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000001','TP7401401',NULL,NULL,'ถุงเย็นใส เจาะรู 12*18',NULL,'UOM-00003',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000002','TP7401402',NULL,NULL,'ถุงเย็นใส เจาะรู 15*25',NULL,'UOM-00003',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000003','TP7401403',NULL,NULL,'ถุงเย็นใส เจาะรู 20*30',NULL,'UOM-00003',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000004','TP7401404',NULL,NULL,'ถุงเย็นใส ไม่เจาะรู 12*18',NULL,'UOM-00003',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000005','TP7401405',NULL,NULL,'ถุงเย็นใส ไม่เจาะรู 15*25',NULL,'UOM-00003',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000006','TP7401406',NULL,NULL,'ถุงเย็นใส ไม่เจาะรู 20*30',NULL,'UOM-00003',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000007','TP7401407',NULL,NULL,'แรปซีล 12”',NULL,'UOM-00006',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000008','TP7401408',NULL,NULL,'ถุงดำ 30x40',NULL,'UOM-00003',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000009','TP7401409',NULL,NULL,'กล่อง EPP 250 กรัม ฝาล็อค',NULL,'UOM-00007',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000010','TP7401410',NULL,NULL,'กระดาษขาวมัน',NULL,'UOM-00003',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000011','TP7401411',NULL,NULL,'ถุงเย็นใส เจาะรู 23*26',NULL,'UOM-00003',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000012','VE5104001',NULL,NULL,'เผือก',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000013','VE5104002',NULL,NULL,'แตงกวา',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000014','VE5104003',NULL,NULL,'แตงร้าน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000015','VE5104004',NULL,NULL,'ใบโหระพา',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000016','VE5104005',NULL,NULL,'ใบกะเพรา',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000017','VE5104006',NULL,NULL,'หัวไชเท้า',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000018','VE5104007',NULL,NULL,'กวางตุ้ง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000019','VE5104008',NULL,NULL,'ข่าแก่',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000020','VE5104009',NULL,NULL,'คะน้าต้น',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000021','VE5104010',NULL,NULL,'คะน้ายอด',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000022','VE5104011',NULL,NULL,'ขึ้นฉ่าย',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000023','VE5104012',NULL,NULL,'ต้นหอม',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000024','VE5104013',NULL,NULL,'ตะไคร้',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000025','VE5104014',NULL,NULL,'ถั่วฝักยาว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000026','VE5104015',NULL,NULL,'บวบเหลี่ยม',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000027','VE5104016',NULL,NULL,'ผักกาดหอม',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000028','VE5104017',NULL,NULL,'ผักชีไทย',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000029','VE5104018',NULL,NULL,'ผักบุ้งจีน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000030','VE5104019',NULL,NULL,'พริกขี้หนู',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000031','VE5104020',NULL,NULL,'พริกจินดาเขียว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000032','VE5104021',NULL,NULL,'พริกจินดาแดง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000033','VE5104022',NULL,NULL,'พริกชี้ฟ้าเขียว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000034','VE5104023',NULL,NULL,'พริกชี้ฟ้าแดง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000035','VE5104024',NULL,NULL,'พริกหนุ่ม',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000036','VE5104025',NULL,NULL,'พริกหยวก',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000037','VE5104026',NULL,NULL,'ฟักเขียว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000038','VE5104027',NULL,NULL,'ฟักทอง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000039','VE5104028',NULL,NULL,'ฟักทองญี่ปุ่น',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000040','VE5104029',NULL,NULL,'มะเขือเทศท้อ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000041','VE5104030',NULL,NULL,'มะเขือเทศสีดา',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000042','VE5104031',NULL,NULL,'มะเขือเปราะ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000043','VE5104032',NULL,NULL,'มะเขือยาว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000044','VE5104033',NULL,NULL,'มะนาว (หน่วย ลูก)',NULL,'UOM-00002',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000045','VE5104034',NULL,NULL,'มะระจีน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000046','VE5104035',NULL,NULL,'มะละกอดิบ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000047','VE5104036',NULL,NULL,'หน่อไม้ฝรั่ง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000048','VE5104037',NULL,NULL,'กวางตุ้งไต้หวัน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000049','VE5104038',NULL,NULL,'ข้าวโพดอ่อนปอกเปลือก',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000050','VE5104039',NULL,NULL,'รากผักชี',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000051','VE5104040',NULL,NULL,'ผักชีฝรั่ง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000052','VE5104041',NULL,NULL,'ชุดต้มยำ (หน่วย ชุด)',NULL,'UOM-00004',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000053','VE5104042',NULL,NULL,'ขิงอ่อน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000054','VE5104043',NULL,NULL,'ขิงแก่',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000055','VE5104044',NULL,NULL,'กระเทียมแกะ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000056','VE5104045',NULL,NULL,'กะหล่าปลี',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000057','VE5104046',NULL,NULL,'พริกขี้หนูแดงเด็ด',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000058','VE5104047',NULL,NULL,'พริกขี้หนูเขียวเด็ด',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000059','VE5104048',NULL,NULL,'กระเทียมจีนหัวใหญ่ แกะกลีบ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000060','VE5104049',NULL,NULL,'กระเทียมจีนหัวเล็ก แกะกลีบ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000061','VE5104050',NULL,NULL,'เห็ดออรินจิ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000062','VE5104051',NULL,NULL,'แครอท',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000063','VE5104052',NULL,NULL,'เห็ดหูหนูดำ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000064','VE5104053',NULL,NULL,'มันฝรั่ง คัดพิเศษ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000065','VE5104054',NULL,NULL,'ใบมะกรูดเด็ด',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000066','VE5104055',NULL,NULL,'ข่าอ่อน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000067','VE5104056',NULL,NULL,'กุยช่ายขาว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000068','VE5104057',NULL,NULL,'ผักกาดขาวปลี-หัว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000069','VE5104058',NULL,NULL,'พริกหวานเขียว (หน่วย ลูก)',NULL,'UOM-00002',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000070','VE5104059',NULL,NULL,'พริกหวานแดง (หน่วย ลูก)',NULL,'UOM-00002',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000071','VE5104060',NULL,NULL,'พริกหวานเหลือง (หน่วย ลูก)',NULL,'UOM-00002',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000072','VE5104061',NULL,NULL,'หอมหัวใหญ่ปอกตัดหัวท้าย',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000073','VE5104062',NULL,NULL,'พริกไทยอ่อน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000074','VE5104063',NULL,NULL,'หอมแขกปอกหัวใหญ่',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000075','VE5104064',NULL,NULL,'กระชายหัว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000076','VE5104065',NULL,NULL,'หอมแดงเล็ก',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000077','VE5104066',NULL,NULL,'หอมแดงเล็กปอก',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000078','VE5104068',NULL,NULL,'ผักบุ้งไทย (ผักบุ้งโฟ)',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000079','VE5104069',NULL,NULL,'เรดคอรัล (สลัดแดง)',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000080','VE5104070',NULL,NULL,'พริกสดเหลือง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000081','VE5104071',NULL,NULL,'พริกสดดาสั้น',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000082','VE5104072',NULL,NULL,'สะระแหน่',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000083','VE5104073',NULL,NULL,'ข้าวโพดหวาน (หน่วย ฝัก)',NULL,'UOM-00005',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000084','VE5104074',NULL,NULL,'ผักชีลาว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000085','VE5104075',NULL,NULL,'มะเขือพวง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000086','VE5104076',NULL,NULL,'มะเขือเสวย',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000087','VE5104077',NULL,NULL,'มะระขี้นก',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000088','VE5104078',NULL,NULL,'ถั่วพู',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000089','VE5104079',NULL,NULL,'พริกขี้ฟ้าเหลือง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000090','VE5104080',NULL,NULL,'ต้นอ่อนทานตะวัน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000091','VE5104081',NULL,NULL,'พริกขี้หนูเขียว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000092','VE5104082',NULL,NULL,'ขมิ้นขาว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000093','VE5104083',NULL,NULL,'ขมิ้นเหลือง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000094','VE5104084',NULL,NULL,'ใบกุ้ยช่ายเขียว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000095','VE5104085',NULL,NULL,'ดอกกุ้ยช่าย',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000096','VE5104086',NULL,NULL,'ชะอม',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000097','VE5104087',NULL,NULL,'ใบแมงลัก',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000098','VE5104088',NULL,NULL,'ถั่วแขก',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000099','VE5104089',NULL,NULL,'พริกขี้หนูสวน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000100','VE5104090',NULL,NULL,'ผักโขมไทย',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000101','VE5104091',NULL,NULL,'กระเจ๊ียบเขียว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000102','VE5104092',NULL,NULL,'สายบัว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000103','VE5104093',NULL,NULL,'มะเขือเทศโทมัส',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000104','VE5104094',NULL,NULL,'หอมใหญ่',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000105','VE5104095',NULL,NULL,'มันฝรั่ง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000106','VE5104096',NULL,NULL,'กะหล่าปลีม่วง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000107','VE5104097',NULL,NULL,'แตงกวาญี่ปุ่น',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000108','VE5104098',NULL,NULL,'เซเลอรี (จีน)',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000109','VE5104099',NULL,NULL,'ซูกินี กก.ละ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000110','VE5104100',NULL,NULL,'ชุดตม้จืด (ถาด)',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000111','VE5104101',NULL,NULL,'พริกหวาน 3 สี (หน่วยแพ็ก)',NULL,'UOM-00003',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000112','VE5104102',NULL,NULL,'ยอดฟักแม้ว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000113','VE5104103',NULL,NULL,'มะเขือเทศราชินี',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000114','VE5104104',NULL,NULL,'ฟักแก่',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000115','VE5104105',NULL,NULL,'กรีนโอ๊ค',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000116','VE5104106',NULL,NULL,'เรดโอ๊ค',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000117','VE5104107',NULL,NULL,'คอส',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000118','VE5104108',NULL,NULL,'เรดคอรัล',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000119','VE5104109',NULL,NULL,'ถั่วลันเตา',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000120','VE5104110',NULL,NULL,'หัวปลี',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000121','VE5104111',NULL,NULL,'หน่อไม้หวาน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000122','VE5104112',NULL,NULL,'เห็ดฟาง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000123','VE5104113',NULL,NULL,'เห็ดนางรมไทย',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000124','VE5104114',NULL,NULL,'สะตอฝัก',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000125','VE5104115',NULL,NULL,'สะตอแกะ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000126','VE5104116',NULL,NULL,'หน่อเหรียง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000127','VE5104117',NULL,NULL,'ขิงฝอย',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000128','VE5104118',NULL,NULL,'ถั่วงอก',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000129','VE5104119',NULL,NULL,'สายบัว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000130','VE5104120',NULL,NULL,'มะเขือพวงเด็ดก้าน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000131','VE5104121',NULL,NULL,'บัวหิมะ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000132','VE5104122',NULL,NULL,'ใบชะพลู',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000133','VE5104123',NULL,NULL,'ดอกแค',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000134','VE5104124',NULL,NULL,'ฟักทองสังขยา',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000135','VE5104125',NULL,NULL,'ผักกะเฉด',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000136','VE5104126',NULL,NULL,'ผักกูด',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000137','VE5104127',NULL,NULL,'ผักแพว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000138','VE5104128',NULL,NULL,'กวางตุ้งดอก',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000139','VE5104129',NULL,NULL,'ยอดมะพร้าว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000140','VE5104130',NULL,NULL,'พริกกะเหรี่ยง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000141','VE5104131',NULL,NULL,'ต้นหอมญ่ีปุ่ น (หน่วย กก.)',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000142','VE5104132',NULL,NULL,'ดอกหอม',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000143','VE5104133',NULL,NULL,'ดอกโสน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000144','VE5104134',NULL,NULL,'มะนาวเหลืองเลมอน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000145','VE5104135',NULL,NULL,'มะเขือเทศเชอรี่เหลือง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000146','VE5104136',NULL,NULL,'ชุดผัดฉ่า (ถาด)',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000147','VE5104137',NULL,NULL,'เห็ดหอมสด',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000148','VE5104138',NULL,NULL,'เห็ดแชมปิญองสด',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000149','VE5104139',NULL,NULL,'ผักโขมจีน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000150','VE5104140',NULL,NULL,'บัวหิมะ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000151','VE5104141',NULL,NULL,'กรีนคอส',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000152','VE5104142',NULL,NULL,'เรดคอส',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000153','VE5104143',NULL,NULL,'มินิคอส',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000154','VE5104144',NULL,NULL,'เรดบัตตาเวียร์',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000155','VE5104145',NULL,NULL,'กรีนคอรัล',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000156','VE5104146',NULL,NULL,'ฟิลเล่ย์',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000157','VE5104147',NULL,NULL,'มะเขือ 3 สี',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000158','VE5104148',NULL,NULL,'ยอดซาโยเต้',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000159','VE5104149',NULL,NULL,'ใบบัวบก',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000160','VE5104150',NULL,NULL,'ผกัแขยง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000161','VE5104151',NULL,NULL,'ยอดใบเหรียง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000162','VE5104152',NULL,NULL,'ใบเตย',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000163','VE5104153',NULL,NULL,'พริกชี้ฟ้าเหลือง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000164','VE5104154',NULL,NULL,'ยอดตำลึง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000165','VE5104155',NULL,NULL,'ดอกผักปลัง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000166','VE5104156',NULL,NULL,'ก้านคูน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000167','VE5104157',NULL,NULL,'เห็ดนางฟ้าดอกอ่อน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000168','VE5104158',NULL,NULL,'ไหลบัว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000169','VE5104159',NULL,NULL,'ใบชะมวง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000170','VE5104160',NULL,NULL,'ผักหวานป่า',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000171','VE5104161',NULL,NULL,'มะเขือม่วงเล็ก',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000172','VE5104162',NULL,NULL,'ลูกมะกรูด',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000173','VE5104163',NULL,NULL,'มะเขือขาว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000174','VE5104164',NULL,NULL,'หอมแดงใหญ่',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000175','VE5104165',NULL,NULL,'ต้นกระเทียมจีน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000176','VE5104166',NULL,NULL,'จินจูฉ่าย',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000177','VE5104167',NULL,NULL,'หน่อไม้จีน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000178','VE5104168',NULL,NULL,'ตั้งโอ๋',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000179','VE5104169',NULL,NULL,'น้าเต้า',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000180','VE5104170',NULL,NULL,'กระชายฝอย',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000181','VE5104171',NULL,NULL,'กระเทียมกลีบกลาง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000182','VE5104172',NULL,NULL,'พริกขี้หนูแดง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000183','VE5104173',NULL,NULL,'พริกชี้ฟ้าเขียว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000184','VE5104174',NULL,NULL,'พริกชี้ฟ้าแห้ง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000185','VE5104175',NULL,NULL,'ผักไต้หวัน (ฮ่องเต้)',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000186','VE5104176',NULL,NULL,'คะน้าฮ่องกง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000187','VE5104177',NULL,NULL,'ใบตอง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000188','VE5104178',NULL,NULL,'พริกขี้หนูแห้ง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000189','VE5104179',NULL,NULL,'พาสล่ี',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000190','VE5104180',NULL,NULL,'เห็ดเขม็ทอง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000191','VE5104181',NULL,NULL,'เห็ดชิเมจิดำ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000192','VE5104182',NULL,NULL,'เห็ดโคนหิมะ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000193','VE5104183',NULL,NULL,'ตำลึงใบ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000194','VE5104184',NULL,NULL,'บร็อคโคลี',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000195','VE5104185',NULL,NULL,'มันเทศ',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000196','VE5104186',NULL,NULL,'ปวยเล้ง',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000197','VE5104187',NULL,NULL,'กระเทียมกลีบเล็ก',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000198','VE5104188',NULL,NULL,'กระเทียมกลีบใหญ่',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000199','VE5104189',NULL,NULL,'สับปะรด (ลูก)',NULL,'UOM-00002',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000200','VE5104190',NULL,NULL,'แตงโมกินรี/ซอนญ่า',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000201','VE5104191',NULL,NULL,'พริกสดเขียว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000202','VE5104192',NULL,NULL,'กระเทียมแกะ กลีบเล็ก',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000203','VE5104193',NULL,NULL,'กระเทียมแกะ กลีบใหญ่',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000204','VE5104194',NULL,NULL,'หอมแขก',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000205','VE5104195',NULL,NULL,'หอมหัวใหญ่',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000206','VE5104196',NULL,NULL,'ชุดผักรวม แพ็กละ',NULL,'UOM-00003',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000207','VE5104197',NULL,NULL,'ชุดผักชาบู แพ็กละ',NULL,'UOM-00003',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000208','VE5104198',NULL,NULL,'ชุดผักปิ้งย่าง แพ็กละ',NULL,'UOM-00003',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000209','VE5104199',NULL,NULL,'ชุดผกัสุก้ี แพคละ',NULL,'UOM-00003',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000210','VE5104200',NULL,NULL,'เห็ดชิเมจิขาว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 INSERT INTO public.product (id,code,sku_code,bar_code,name,description,base_uom_id,active,created_at,updated_at) VALUES
                                 	 ('PRD-000211','VE5104201',NULL,NULL,'กระเทียมหัว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000212','VE5104202',NULL,NULL,'ยอดมะระแม้ว',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000213','VE5104203',NULL,NULL,'ลูกมะระหวาน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000214','VE5104204',NULL,NULL,'ผักคะน้าตันอัวน',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075'),
                                 	 ('PRD-000215','VE5104205',NULL,NULL,'ดอกกะหล่า',NULL,'UOM-00001',true,'2025-10-21 15:31:28.075','2025-10-21 15:31:28.075');
                                 """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
