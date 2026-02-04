using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCF.API.Migrations
{
    /// <inheritdoc />
    public partial class InitCreated : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:stock_move_type", "IN,OUT,ADJ,TRN");

            migrationBuilder.CreateTable(
                name: "customer",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("customer_pk", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "delivery_round",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    round_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    round_no = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    start_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValueSql: "'OPEN'::character varying"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("delivery_round_pk", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "key_config",
                columns: table => new
                {
                    key_table = table.Column<string>(type: "text", nullable: false),
                    key_column = table.Column<string>(type: "text", nullable: false, defaultValueSql: "'id'::text"),
                    key_table_column_fk = table.Column<string>(type: "text", nullable: true),
                    prefix_table = table.Column<string>(type: "text", nullable: true),
                    prefix_column = table.Column<string>(type: "text", nullable: true),
                    prefix_column_ref = table.Column<string>(type: "text", nullable: true),
                    prefix = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    suffix = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    separator = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    key_format = table.Column<string>(type: "text", nullable: true, comment: "\nDefines the custom key generation format for the specified table.\n\nSupported placeholders:\n{PREFIX}    : Prefix value from configuration (e.g., \"EMP\", \"BO\").\n{FK}        : Foreign key value fetched dynamically (e.g., branch code).\n{SEPARATOR} : Separator character (e.g., \"-\", \"/\") from configuration.\n{YEAR}      : Current year (4 digits).\n{MONTH}     : Current month (2 digits, zero-padded).\n{WEEK}      : Current ISO week number (2 digits, zero-padded).\n{DAY}       : Current day of month (2 digits, zero-padded).\n{RUNNO}     : Auto-increment running number (zero-padded based on run_size).\n{SUFFIX}    : Suffix value from configuration (optional).\n\nExample: {PREFIX}-{YEAR}{MONTH}-{RUNNO}{SUFFIX} → \"EMP-202504-0001E\".\n"),
                    run_size = table.Column<int>(type: "integer", nullable: false),
                    reset_by = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("key_config_pk", x => x.key_table);
                },
                comment: "\nConfiguration table for dynamic key generation.\n\nEach record defines how to generate a unique key for a specific table, \nincluding prefix, separator, suffix, running number size, reset period (yearly, monthly, weekly, daily, none), \nforeign key prefix source, and custom key format.\n");

            migrationBuilder.CreateTable(
                name: "key_config_child",
                columns: table => new
                {
                    parent_table = table.Column<string>(type: "text", nullable: false),
                    child_table = table.Column<string>(type: "text", nullable: false),
                    parent_key_column = table.Column<string>(type: "text", nullable: false),
                    child_key_column = table.Column<string>(type: "text", nullable: false),
                    child_parent_key_column = table.Column<string>(type: "text", nullable: false),
                    runno_size = table.Column<int>(type: "integer", nullable: true, defaultValue: 3),
                    separator = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true, defaultValueSql: "'-'::character varying"),
                    status_column = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    allowed_statuses = table.Column<List<string>>(type: "text[]", nullable: true),
                    cleanup_statuses = table.Column<List<string>>(type: "text[]", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("key_config_child_pk", x => new { x.parent_table, x.child_table });
                });

            migrationBuilder.CreateTable(
                name: "key_generated",
                columns: table => new
                {
                    key_table = table.Column<string>(type: "text", nullable: false),
                    key_prefix = table.Column<string>(type: "text", nullable: false),
                    on_year = table.Column<int>(type: "integer", nullable: true),
                    on_month = table.Column<int>(type: "integer", nullable: true),
                    on_week = table.Column<int>(type: "integer", nullable: true),
                    on_day = table.Column<int>(type: "integer", nullable: true),
                    last_runno = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    last_key = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("key_generated_pk", x => new { x.key_table, x.key_prefix });
                });

            migrationBuilder.CreateTable(
                name: "key_parent_tracker",
                columns: table => new
                {
                    parent_table = table.Column<string>(type: "text", nullable: false),
                    parent_id = table.Column<string>(type: "text", nullable: false),
                    last_runno = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    last_key = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("key_parent_tracker_pk", x => new { x.parent_table, x.parent_id });
                });

            migrationBuilder.CreateTable(
                name: "permissions",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    resource = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Resource/Table ที่เข้าถึง (เช่น Product, Customer)"),
                    action = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, comment: "การกระทำ (Create, Read, Update, Delete, Approve, etc.)"),
                    description = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    active = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_permissions", x => x.id);
                },
                comment: "สิทธิ์การเข้าถึง - กำหนดสิทธิ์ในการทำงานแต่ละอย่าง");

            migrationBuilder.CreateTable(
                name: "price_list",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    currency = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false, defaultValueSql: "'THB'::character varying"),
                    active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("price_list_pk", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "sales_order",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    order_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValueSql: "'CONFIRMED'::character varying"),
                    remark = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("sales_order_pk", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "supplier",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    contact_person = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true, comment: "Contact person name at supplier"),
                    contact_phone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "Contact phone number"),
                    contact_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true, comment: "Contact email address"),
                    address = table.Column<string>(type: "text", nullable: true, comment: "Supplier physical address"),
                    tax_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "Tax identification number"),
                    payment_terms = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "Payment terms (e.g., NET30, COD, NET15)"),
                    currency = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true, defaultValueSql: "'THB'::character varying", comment: "Default currency for this supplier (default THB)"),
                    notes = table.Column<string>(type: "text", nullable: true, comment: "Additional notes about this supplier"),
                    rating = table.Column<decimal>(type: "numeric(3,2)", precision: 3, scale: 2, nullable: true, comment: "Supplier rating from 0.00 to 5.00"),
                    created_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "User who created this supplier record"),
                    updated_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "User who last updated this supplier record")
                },
                constraints: table =>
                {
                    table.PrimaryKey("supplier_pk", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "uom",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("uom_pk", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "รหัสผู้ใช้งาน (auto-generated by trigger)"),
                    username = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "ชื่อผู้ใช้งาน (unique, minimum 3 characters)"),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false, comment: "อีเมล์ (unique, validated format)"),
                    password_hash = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false, comment: "Password ที่ hash แล้วด้วย BCrypt"),
                    first_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    last_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true, comment: "สถานะการใช้งาน (true = active, false = disabled)"),
                    email_verified = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false, comment: "อีเมล์ยืนยันแล้วหรือยัง"),
                    email_verification_token = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email_verification_expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    password_reset_token = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    password_reset_expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_login_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    failed_login_attempts = table.Column<int>(type: "integer", nullable: true, defaultValue: 0, comment: "จำนวนครั้งที่ login ผิดติดต่อกัน"),
                    locked_until = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "ล็อค account จนถึงเวลานี้ (NULL = ไม่ล็อค)"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    created_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    updated_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    theme_preference = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true, defaultValueSql: "'gojo'::character varying", comment: "Theme ที่ผู้ใช้เลือก (gojo|natural|earth|ocean) - default: gojo")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                    table.ForeignKey(
                        name: "fk_users_created_by",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_users_updated_by",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id");
                },
                comment: "ผู้ใช้งานในระบบ - เก็บข้อมูลผู้ใช้งาน credentials และสถานะ");

            migrationBuilder.CreateTable(
                name: "warehouse",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("warehouse_pk", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "customer_price_list",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    customer_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    price_list_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("customer_price_list_pk", x => x.id);
                    table.ForeignKey(
                        name: "customer_price_list_customer_id_fk",
                        column: x => x.customer_id,
                        principalTable: "customer",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "customer_price_list_price_list_id_fk",
                        column: x => x.price_list_id,
                        principalTable: "price_list",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "purchase_order",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    supplier_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    order_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    expected_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    expected_round = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValueSql: "'CONFIRMED'::character varying"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("purchase_order_pk", x => x.id);
                    table.ForeignKey(
                        name: "purchase_order_supplier_id_fk",
                        column: x => x.supplier_id,
                        principalTable: "supplier",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "product",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    sku_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    bar_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    base_uom_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("product_pk", x => x.id);
                    table.ForeignKey(
                        name: "product_base_uom_id_uom_fk",
                        column: x => x.base_uom_id,
                        principalTable: "uom",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    user_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    username = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    action = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "การกระทำที่ทำ (Resource.Action format)"),
                    resource = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Resource/Table ที่เข้าถึง"),
                    resource_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "ID ของ resource ที่เข้าถึง"),
                    operation = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false, comment: "ประเภทของการกระทำ (CREATE, READ, UPDATE, DELETE, etc.)"),
                    old_values = table.Column<string>(type: "jsonb", nullable: true, comment: "ค่าเดิมก่อนการแก้ไข (JSON format)"),
                    new_values = table.Column<string>(type: "jsonb", nullable: true, comment: "ค่าใหม่หลังการแก้ไข (JSON format)"),
                    ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    user_agent = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_logs", x => x.id);
                    table.ForeignKey(
                        name: "fk_audit_logs_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                },
                comment: "Audit Logs - บันทึกการทำงานทั้งหมดในระบบ");

            migrationBuilder.CreateTable(
                name: "email_verification_requests",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    user_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    token = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    verified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "เวลาที่ยืนยันอีเมล์ (NULL = ยังไม่ได้ยืนยัน)"),
                    ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_email_verification_requests", x => x.id);
                    table.ForeignKey(
                        name: "fk_email_verification_requests_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Email Verification Requests - คำขอยืนยันอีเมล์");

            migrationBuilder.CreateTable(
                name: "login_history",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    user_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    username = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    login_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    logout_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    user_agent = table.Column<string>(type: "text", nullable: true),
                    device_info = table.Column<string>(type: "text", nullable: true),
                    successful = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true, comment: "Login สำเร็จหรือไม่"),
                    failure_reason = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true, comment: "เหตุผลที่ login ไม่สำเร็จ"),
                    session_token = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_login_history", x => x.id);
                    table.ForeignKey(
                        name: "fk_login_history_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "ประวัติการเข้าสู่ระบบ - บันทึกทั้งสำเร็จและไม่สำเร็จ");

            migrationBuilder.CreateTable(
                name: "password_reset_requests",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    user_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    token = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    used_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "เวลาที่ใช้ token (NULL = ยังไม่ได้ใช้)"),
                    ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_password_reset_requests", x => x.id);
                    table.ForeignKey(
                        name: "fk_password_reset_requests_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Password Reset Requests - คำขอ reset password");

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    user_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    token = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false, comment: "Refresh token (unique, 512 characters)"),
                    expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    created_by_ip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    revoked_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "เวลาที่ revoke token (NULL = active)"),
                    revoked_by_ip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    replaced_by_token = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true, comment: "Token ใหม่ที่แทนที่ token นี้ (token rotation)"),
                    device_info = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_refresh_tokens", x => x.id);
                    table.ForeignKey(
                        name: "fk_refresh_tokens_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "JWT Refresh Tokens - ใช้ในการสร้าง access token ใหม่");

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "ชื่อ role (unique, alphanumeric + underscore)"),
                    display_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false, comment: "ชื่อแสดงผล"),
                    description = table.Column<string>(type: "text", nullable: true),
                    system_role = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false, comment: "Role ของระบบ (true = ไม่สามารถลบได้)"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    created_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    updated_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_roles", x => x.id);
                    table.ForeignKey(
                        name: "fk_roles_created_by",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_roles_updated_by",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id");
                },
                comment: "บทบาทในระบบ - กำหนดกลุ่มสิทธิ์สำหรับผู้ใช้งาน");

            migrationBuilder.CreateTable(
                name: "user_permissions",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    user_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    permission_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    granted = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true, comment: "true = ให้สิทธิ์พิเศษ, false = เพิกถอนสิทธิ์"),
                    granted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    granted_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "วันหมดอายุของสิทธิ์ (NULL = ไม่หมดอายุ)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_permissions", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_permissions_granted_by",
                        column: x => x.granted_by,
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_user_permissions_permission",
                        column: x => x.permission_id,
                        principalTable: "permissions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_permissions_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "สิทธิ์เฉพาะบุคคล - Override สิทธิ์ที่ได้จาก Role");

            migrationBuilder.CreateTable(
                name: "allocation",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    round_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    customer_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    product_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    qty_base = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("allocation_pk", x => x.id);
                    table.ForeignKey(
                        name: "allocation_customer_id_fk",
                        column: x => x.customer_id,
                        principalTable: "customer",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "allocation_product_id_fk",
                        column: x => x.product_id,
                        principalTable: "product",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "allocation_round_id_fk",
                        column: x => x.round_id,
                        principalTable: "delivery_round",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "product_price",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    price_list_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    product_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    uom_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    price = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    start_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    end_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("product_price_pk", x => x.id);
                    table.ForeignKey(
                        name: "product_price_price_list_id_fk",
                        column: x => x.price_list_id,
                        principalTable: "price_list",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "product_price_product_id_fk",
                        column: x => x.product_id,
                        principalTable: "product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "product_price_uom_id_fk",
                        column: x => x.uom_id,
                        principalTable: "uom",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "product_uom",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    product_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    uom_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ratio_to_base = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    effective_from = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    effective_to = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_default_sell = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    note = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("product_uom_pk", x => x.id);
                    table.ForeignKey(
                        name: "product_uom_id_uom_fk",
                        column: x => x.uom_id,
                        principalTable: "uom",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "product_uom_product_id_fk",
                        column: x => x.product_id,
                        principalTable: "product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "purchase_order_line",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    po_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    product_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    qty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    uom_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    unit_cost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    line_cost = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("purchase_order_line_pk", x => x.id);
                    table.ForeignKey(
                        name: "purchase_order_line_po_id_fk",
                        column: x => x.po_id,
                        principalTable: "purchase_order",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "purchase_order_line_product_id_fk",
                        column: x => x.product_id,
                        principalTable: "product",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "purchase_order_line_uom_id_fk",
                        column: x => x.uom_id,
                        principalTable: "uom",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "sales_order_line",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    order_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    customer_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    product_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    qty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    uom_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    price = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    line_total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    need_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    round_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("sales_order_line_pk", x => x.id);
                    table.ForeignKey(
                        name: "sales_order_line_customer_id_fk",
                        column: x => x.customer_id,
                        principalTable: "customer",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "sales_order_line_order_id_fk",
                        column: x => x.order_id,
                        principalTable: "sales_order",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "sales_order_line_product_id_fk",
                        column: x => x.product_id,
                        principalTable: "product",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "sales_order_line_round_id_fkey",
                        column: x => x.round_id,
                        principalTable: "delivery_round",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "sales_order_line_uom_id_fk",
                        column: x => x.uom_id,
                        principalTable: "uom",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "stock_lot",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    product_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    warehouse_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    lot_no = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    received_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    uom_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    qty_on_hand = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    unit_cost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("stock_lot_pk", x => x.id);
                    table.ForeignKey(
                        name: "stock_lot_product_id_fk",
                        column: x => x.product_id,
                        principalTable: "product",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "stock_lot_uom_id_fk",
                        column: x => x.uom_id,
                        principalTable: "uom",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "stock_lot_warehouse_id_fk",
                        column: x => x.warehouse_id,
                        principalTable: "warehouse",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "supplier_products",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Primary key"),
                    supplier_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Foreign key to supplier table"),
                    product_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Foreign key to product table"),
                    supplier_product_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "Supplier's code for this product"),
                    supplier_product_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true, comment: "Supplier's name for this product"),
                    uom_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Unit of measure for pricing"),
                    unit_price = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true, comment: "Price per unit"),
                    currency = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true, defaultValueSql: "'THB'::character varying", comment: "Currency code (default THB)"),
                    min_order_qty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: true, comment: "Minimum order quantity"),
                    lead_time_days = table.Column<int>(type: "integer", nullable: true, comment: "Lead time in days for delivery"),
                    is_preferred = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false, comment: "Whether this is the preferred supplier for this product"),
                    active = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true, comment: "Whether this mapping is currently active"),
                    effective_from = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "Start date of this price/mapping"),
                    effective_to = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "End date of this price/mapping (null = no end)"),
                    notes = table.Column<string>(type: "text", nullable: true, comment: "Additional notes about this supplier-product relationship"),
                    created_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "User who created this record"),
                    updated_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "User who last updated this record"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "Creation timestamp"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP", comment: "Last update timestamp")
                },
                constraints: table =>
                {
                    table.PrimaryKey("supplier_products_pk", x => x.id);
                    table.ForeignKey(
                        name: "supplier_products_product_fk",
                        column: x => x.product_id,
                        principalTable: "product",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "supplier_products_supplier_fk",
                        column: x => x.supplier_id,
                        principalTable: "supplier",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "supplier_products_uom_fk",
                        column: x => x.uom_id,
                        principalTable: "uom",
                        principalColumn: "id");
                },
                comment: "Mapping between suppliers and products with pricing and lead time information");

            migrationBuilder.CreateTable(
                name: "login_sessions",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    user_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    session_token = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false, comment: "Session token (included in JWT)"),
                    refresh_token_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    user_agent = table.Column<string>(type: "text", nullable: true),
                    device_info = table.Column<string>(type: "text", nullable: true),
                    started_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    last_activity_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP", comment: "เวลาที่มีการใช้งานล่าสุด"),
                    expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    active = table.Column<bool>(type: "boolean", nullable: true, defaultValue: true, comment: "Session active หรือไม่ (logout = false)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_login_sessions", x => x.id);
                    table.ForeignKey(
                        name: "fk_login_sessions_refresh_token",
                        column: x => x.refresh_token_id,
                        principalTable: "refresh_tokens",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_login_sessions_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "User Sessions - ติดตาม active sessions ของผู้ใช้งาน");

            migrationBuilder.CreateTable(
                name: "role_permissions",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    role_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    permission_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    granted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    granted_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_role_permissions", x => x.id);
                    table.ForeignKey(
                        name: "fk_role_permissions_granted_by",
                        column: x => x.granted_by,
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_role_permissions_permission",
                        column: x => x.permission_id,
                        principalTable: "permissions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_role_permissions_role",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "ความสัมพันธ์ Role-Permission - กำหนดสิทธิ์ให้กับ Role");

            migrationBuilder.CreateTable(
                name: "user_roles",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    user_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    role_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    assigned_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP"),
                    assigned_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_roles", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_roles_assigned_by",
                        column: x => x.assigned_by,
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_user_roles_role",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_roles_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "ความสัมพันธ์ User-Role - ผู้ใช้งานสามารถมีหลาย Roles");

            migrationBuilder.CreateTable(
                name: "stock_move",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    product_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    warehouse_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    lot_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ref_table = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ref_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    qty_base = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    unit_cost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    move_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    round_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("stock_move_pk", x => x.id);
                    table.ForeignKey(
                        name: "stock_move_lot_id_fk",
                        column: x => x.lot_id,
                        principalTable: "stock_lot",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "stock_move_product_id_fk",
                        column: x => x.product_id,
                        principalTable: "product",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "stock_move_round_id_fk",
                        column: x => x.round_id,
                        principalTable: "delivery_round",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "stock_move_warehouse_id_fk",
                        column: x => x.warehouse_id,
                        principalTable: "warehouse",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "allocation_uq",
                table: "allocation",
                columns: new[] { "round_id", "customer_id", "product_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_allocation_customer_id",
                table: "allocation",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_allocation_product_id",
                table: "allocation",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "idx_audit_logs_created_at",
                table: "audit_logs",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "idx_audit_logs_new_values",
                table: "audit_logs",
                column: "new_values")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "idx_audit_logs_old_values",
                table: "audit_logs",
                column: "old_values")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "idx_audit_logs_operation",
                table: "audit_logs",
                column: "operation");

            migrationBuilder.CreateIndex(
                name: "idx_audit_logs_resource",
                table: "audit_logs",
                column: "resource");

            migrationBuilder.CreateIndex(
                name: "idx_audit_logs_resource_id",
                table: "audit_logs",
                column: "resource_id");

            migrationBuilder.CreateIndex(
                name: "idx_audit_logs_user_id",
                table: "audit_logs",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "idx_audit_logs_username",
                table: "audit_logs",
                column: "username");

            migrationBuilder.CreateIndex(
                name: "customer_code_uq",
                table: "customer",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "customer_price_list_uq",
                table: "customer_price_list",
                columns: new[] { "customer_id", "price_list_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_price_list_price_list_id",
                table: "customer_price_list",
                column: "price_list_id");

            migrationBuilder.CreateIndex(
                name: "round_uq",
                table: "delivery_round",
                columns: new[] { "round_date", "round_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "email_verification_requests_token_key",
                table: "email_verification_requests",
                column: "token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_email_verification_requests_expires_at",
                table: "email_verification_requests",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "idx_email_verification_requests_token",
                table: "email_verification_requests",
                column: "token");

            migrationBuilder.CreateIndex(
                name: "idx_email_verification_requests_user_id",
                table: "email_verification_requests",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "idx_login_history_login_at",
                table: "login_history",
                column: "login_at");

            migrationBuilder.CreateIndex(
                name: "idx_login_history_session_token",
                table: "login_history",
                column: "session_token");

            migrationBuilder.CreateIndex(
                name: "idx_login_history_successful",
                table: "login_history",
                column: "successful");

            migrationBuilder.CreateIndex(
                name: "idx_login_history_user_id",
                table: "login_history",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "idx_login_sessions_active",
                table: "login_sessions",
                column: "active");

            migrationBuilder.CreateIndex(
                name: "idx_login_sessions_expires_at",
                table: "login_sessions",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "idx_login_sessions_session_token",
                table: "login_sessions",
                column: "session_token");

            migrationBuilder.CreateIndex(
                name: "idx_login_sessions_user_id",
                table: "login_sessions",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_login_sessions_refresh_token_id",
                table: "login_sessions",
                column: "refresh_token_id");

            migrationBuilder.CreateIndex(
                name: "login_sessions_session_token_key",
                table: "login_sessions",
                column: "session_token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_password_reset_requests_expires_at",
                table: "password_reset_requests",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "idx_password_reset_requests_token",
                table: "password_reset_requests",
                column: "token");

            migrationBuilder.CreateIndex(
                name: "idx_password_reset_requests_user_id",
                table: "password_reset_requests",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "password_reset_requests_token_key",
                table: "password_reset_requests",
                column: "token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_permissions_action",
                table: "permissions",
                column: "action");

            migrationBuilder.CreateIndex(
                name: "idx_permissions_resource",
                table: "permissions",
                column: "resource");

            migrationBuilder.CreateIndex(
                name: "uq_permissions_resource_action",
                table: "permissions",
                columns: new[] { "resource", "action" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_product_base_uom_id",
                table: "product",
                column: "base_uom_id");

            migrationBuilder.CreateIndex(
                name: "product_code_uq",
                table: "product",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_product_price_product_id",
                table: "product_price",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_price_uom_id",
                table: "product_price",
                column: "uom_id");

            migrationBuilder.CreateIndex(
                name: "product_price_uq",
                table: "product_price",
                columns: new[] { "price_list_id", "product_id", "uom_id", "start_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_product_uom_uom_id",
                table: "product_uom",
                column: "uom_id");

            migrationBuilder.CreateIndex(
                name: "product_uom_default_sell_uq",
                table: "product_uom",
                columns: new[] { "product_id", "is_default_sell" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "product_uom_uq",
                table: "product_uom",
                columns: new[] { "product_id", "uom_id", "effective_from" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "purchase_order_uq",
                table: "purchase_order",
                columns: new[] { "supplier_id", "order_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_purchase_order_line_product_id",
                table: "purchase_order_line",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_purchase_order_line_uom_id",
                table: "purchase_order_line",
                column: "uom_id");

            migrationBuilder.CreateIndex(
                name: "purchase_order_line_uq",
                table: "purchase_order_line",
                columns: new[] { "po_id", "product_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_refresh_tokens_expires_at",
                table: "refresh_tokens",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "idx_refresh_tokens_revoked_at",
                table: "refresh_tokens",
                column: "revoked_at");

            migrationBuilder.CreateIndex(
                name: "idx_refresh_tokens_token",
                table: "refresh_tokens",
                column: "token");

            migrationBuilder.CreateIndex(
                name: "idx_refresh_tokens_user_id",
                table: "refresh_tokens",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "refresh_tokens_token_key",
                table: "refresh_tokens",
                column: "token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_role_permissions_permission_id",
                table: "role_permissions",
                column: "permission_id");

            migrationBuilder.CreateIndex(
                name: "idx_role_permissions_role_id",
                table: "role_permissions",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_role_permissions_granted_by",
                table: "role_permissions",
                column: "granted_by");

            migrationBuilder.CreateIndex(
                name: "uk_role_permissions_role_permission",
                table: "role_permissions",
                columns: new[] { "role_id", "permission_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_roles_name",
                table: "roles",
                column: "name");

            migrationBuilder.CreateIndex(
                name: "idx_roles_system_role",
                table: "roles",
                column: "system_role");

            migrationBuilder.CreateIndex(
                name: "IX_roles_created_by",
                table: "roles",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_roles_updated_by",
                table: "roles",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "roles_name_key",
                table: "roles",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sales_order_line_product_id",
                table: "sales_order_line",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_sales_order_line_round_id",
                table: "sales_order_line",
                column: "round_id");

            migrationBuilder.CreateIndex(
                name: "IX_sales_order_line_uom_id",
                table: "sales_order_line",
                column: "uom_id");

            migrationBuilder.CreateIndex(
                name: "sales_order_line_uq",
                table: "sales_order_line",
                columns: new[] { "order_id", "customer_id", "product_id", "need_date", "round_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "sol_01_idx",
                table: "sales_order_line",
                columns: new[] { "customer_id", "product_id", "need_date", "round_id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_lot_uom_id",
                table: "stock_lot",
                column: "uom_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_lot_warehouse_id",
                table: "stock_lot",
                column: "warehouse_id");

            migrationBuilder.CreateIndex(
                name: "stock_lot_01_idx",
                table: "stock_lot",
                columns: new[] { "product_id", "warehouse_id", "received_date" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_move_lot_id",
                table: "stock_move",
                column: "lot_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_move_round_id",
                table: "stock_move",
                column: "round_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_move_warehouse_id",
                table: "stock_move",
                column: "warehouse_id");

            migrationBuilder.CreateIndex(
                name: "stock_move_01_idx",
                table: "stock_move",
                columns: new[] { "product_id", "warehouse_id", "move_time" });

            migrationBuilder.CreateIndex(
                name: "idx_supplier_active",
                table: "supplier",
                column: "active");

            migrationBuilder.CreateIndex(
                name: "idx_supplier_contact_email",
                table: "supplier",
                column: "contact_email");

            migrationBuilder.CreateIndex(
                name: "idx_supplier_created_by",
                table: "supplier",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "idx_supplier_rating",
                table: "supplier",
                column: "rating");

            migrationBuilder.CreateIndex(
                name: "idx_supplier_updated_by",
                table: "supplier",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "supplier_code_uq",
                table: "supplier",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_supplier_products_active",
                table: "supplier_products",
                column: "active");

            migrationBuilder.CreateIndex(
                name: "idx_supplier_products_created_by",
                table: "supplier_products",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "idx_supplier_products_effective",
                table: "supplier_products",
                columns: new[] { "effective_from", "effective_to" });

            migrationBuilder.CreateIndex(
                name: "idx_supplier_products_preferred",
                table: "supplier_products",
                columns: new[] { "is_preferred", "active" });

            migrationBuilder.CreateIndex(
                name: "idx_supplier_products_product",
                table: "supplier_products",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "idx_supplier_products_supplier",
                table: "supplier_products",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "idx_supplier_products_updated_by",
                table: "supplier_products",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_supplier_products_uom_id",
                table: "supplier_products",
                column: "uom_id");

            migrationBuilder.CreateIndex(
                name: "supplier_products_unique",
                table: "supplier_products",
                columns: new[] { "supplier_id", "product_id", "uom_id", "effective_from" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uom_code_uq",
                table: "uom",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_user_permissions_expires_at",
                table: "user_permissions",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "idx_user_permissions_permission_id",
                table: "user_permissions",
                column: "permission_id");

            migrationBuilder.CreateIndex(
                name: "idx_user_permissions_user_id",
                table: "user_permissions",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_permissions_granted_by",
                table: "user_permissions",
                column: "granted_by");

            migrationBuilder.CreateIndex(
                name: "uk_user_permissions_user_permission",
                table: "user_permissions",
                columns: new[] { "user_id", "permission_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_user_roles_role_id",
                table: "user_roles",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "idx_user_roles_user_id",
                table: "user_roles",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_roles_assigned_by",
                table: "user_roles",
                column: "assigned_by");

            migrationBuilder.CreateIndex(
                name: "uk_user_roles_user_role",
                table: "user_roles",
                columns: new[] { "user_id", "role_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_users_active",
                table: "users",
                column: "active");

            migrationBuilder.CreateIndex(
                name: "idx_users_created_at",
                table: "users",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "idx_users_email",
                table: "users",
                column: "email");

            migrationBuilder.CreateIndex(
                name: "idx_users_theme_preference",
                table: "users",
                column: "theme_preference");

            migrationBuilder.CreateIndex(
                name: "idx_users_username",
                table: "users",
                column: "username");

            migrationBuilder.CreateIndex(
                name: "IX_users_created_by",
                table: "users",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_users_updated_by",
                table: "users",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "users_email_key",
                table: "users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "users_username_key",
                table: "users",
                column: "username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "warehouse_code_uq",
                table: "warehouse",
                column: "code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "allocation");

            migrationBuilder.DropTable(
                name: "audit_logs");

            migrationBuilder.DropTable(
                name: "customer_price_list");

            migrationBuilder.DropTable(
                name: "email_verification_requests");

            migrationBuilder.DropTable(
                name: "key_config");

            migrationBuilder.DropTable(
                name: "key_config_child");

            migrationBuilder.DropTable(
                name: "key_generated");

            migrationBuilder.DropTable(
                name: "key_parent_tracker");

            migrationBuilder.DropTable(
                name: "login_history");

            migrationBuilder.DropTable(
                name: "login_sessions");

            migrationBuilder.DropTable(
                name: "password_reset_requests");

            migrationBuilder.DropTable(
                name: "product_price");

            migrationBuilder.DropTable(
                name: "product_uom");

            migrationBuilder.DropTable(
                name: "purchase_order_line");

            migrationBuilder.DropTable(
                name: "role_permissions");

            migrationBuilder.DropTable(
                name: "sales_order_line");

            migrationBuilder.DropTable(
                name: "stock_move");

            migrationBuilder.DropTable(
                name: "supplier_products");

            migrationBuilder.DropTable(
                name: "user_permissions");

            migrationBuilder.DropTable(
                name: "user_roles");

            migrationBuilder.DropTable(
                name: "refresh_tokens");

            migrationBuilder.DropTable(
                name: "price_list");

            migrationBuilder.DropTable(
                name: "purchase_order");

            migrationBuilder.DropTable(
                name: "customer");

            migrationBuilder.DropTable(
                name: "sales_order");

            migrationBuilder.DropTable(
                name: "stock_lot");

            migrationBuilder.DropTable(
                name: "delivery_round");

            migrationBuilder.DropTable(
                name: "permissions");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "supplier");

            migrationBuilder.DropTable(
                name: "product");

            migrationBuilder.DropTable(
                name: "warehouse");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "uom");
        }
    }
}
