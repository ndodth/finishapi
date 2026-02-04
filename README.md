# ProcureFresh

A modern procurement management system with multi-tier architecture designed to streamline the complete procurement cycle from customer orders to delivery distribution.

## Overview

ProcureFresh manages the end-to-end procurement workflow including:
- 📦 Customer order reception (daily/periodic)
- 🔄 Automatic Purchase Requisition (PR) generation
- 📋 Purchase Order (PO) creation and supplier management
- 🏭 Goods receipt and inventory control (FIFO/AVG costing)
- 🚚 Delivery distribution with route planning
- 📊 Matrix reporting (Product × Customer)

## Technology Stack

### Backend (.NET 9.0)
- **Framework:** .NET 9.0 Web API with Minimal APIs
- **Architecture:** Clean Architecture (CQRS, Domain-Driven Design)
- **Database:** PostgreSQL with Entity Framework Core 9.0
- **Health Monitoring:** Comprehensive `/healthstatus` endpoint
- **Projects:** Multi-project structure (API, Application, Domain, Infrastructure, Shared)

### Frontend (Next.js 14+)
- **Framework:** Next.js 14+ with App Router
- **Language:** TypeScript 5+
- **UI Library:** React 18+ with shadcn/ui components
- **Styling:** Tailwind CSS
- **State Management:** TanStack Query for server state
- **Forms:** React Hook Form + Zod validation
- **i18n:** next-intl (Thai/English)
- **Structure:** Monorepo with Back Office (port 3000) and Front Office (port 3001)

### Mobile (Flutter)
- **Framework:** Flutter 3+ (multi-platform: iOS, Android, Web, Desktop)
- **Architecture:** Clean Architecture with offline-first design
- **Operation Modes:** Hybrid, Online Only, Offline Only
- **State Management:** Provider pattern
- **i18n:** flutter_localizations (Thai/English)
- **Features:** Offline support, automatic sync, multi-theme, health monitoring

## Project Structure

```
pcf/
├── backend/              # .NET 9.0 Backend API
│   ├── PCF.API/         # API Layer (Endpoints, Middleware)
│   ├── PCF.Application/ # Use Cases (CQRS Commands/Queries)
│   ├── PCF.Domain/      # Business Logic (Entities, Domain Services)
│   ├── PCF.Infrastructure/ # Data Access (EF Core, Repositories)
│   └── PCF.Shared/      # Shared Code (Constants, DTOs)
├── frontend/            # Next.js Frontend Monorepo
│   ├── apps/
│   │   ├── bo/         # Back Office (port 3000)
│   │   └── fo/         # Front Office (port 3001)
│   └── packages/       # Shared packages (types, ui, utils)
├── mobile/             # Flutter Mobile App
│   └── pcf_mobile/     # Main mobile application
├── dbscript/           # PostgreSQL Database Scripts (DDL, DML, Functions, Triggers)
└── docker-compose.dev.yml # Optional: Docker Compose for new database setup
```

## Prerequisites

- **Backend:** .NET 9.0 SDK
- **Frontend:** Node.js 18+, pnpm 8+
- **Mobile:** Flutter 3+, Dart 3+
- **Database:** PostgreSQL 15+ (existing database)
- **IDE:** Visual Studio Code (with C#, Flutter extensions)
- **Optional:** Docker (สำหรับ setup database ใหม่)

## Quick Start

### 1. Database Setup

ระบบจะเชื่อมต่อกับ PostgreSQL database ที่มีอยู่แล้ว โดยตั้งค่า connection string ใน `backend/PCF.API/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=your_host;Database=your_database;Username=your_username;Password=your_password;Port=5432"
  }
}
```

**ปรับแต่ง Connection String:**
- แก้ไข `your_host`, `your_database`, `your_username`, `your_password`, และ `Port` ให้ตรงกับ database ของคุณ
- **ตัวอย่าง:** `Host=localhost;Database=pcfdb;Username=postgres;Password=***;Port=5432`
- สำหรับ production **แนะนำอย่างยิ่ง** ให้ใช้ environment variables แทนการเขียน password ใน config file

**การสร้าง Database Schema:**
- หาก database ยังไม่มี schema ให้รันไฟล์ SQL ใน `dbscript/` ตามลำดับ:
  ```
  PCF-001-010000_0001-01-ddl-01.sql  # Table definitions
  PCF-001-010000_0001-01-ddl-02.sql  # Additional tables
  PCF-001-010000_0001-02-dcl-01.sql  # Permissions
  PCF-001-010000_0001-03-fnc-01.sql  # Functions
  PCF-001-010000_0001-03-fnc-02.sql  # More functions
  PCF-001-010000_0001-04-trg-01.sql  # Triggers
  PCF-001-010000_0001-05-dml-01.sql  # Initial data
  PCF-001-010000_0001-05-dml-02.sql  # More data
  ```

**หมายเหตุ:** หากต้องการ setup database ใหม่ด้วย Docker สามารถใช้ `docker-compose.dev.yml` ได้:
```bash
docker-compose -f docker-compose.dev.yml up -d
```

### 2. Backend Setup

```bash
# Navigate to backend
cd backend/PCF.API

# Restore dependencies
dotnet restore

# Apply database migrations (ถ้า schema ถูกสร้างด้วย SQL scripts แล้ว ขั้นตอนนี้อาจข้ามได้)
dotnet ef database update

# Run in development mode (port 5101)
dotnet run dev

# Or watch mode (auto-reload)
dotnet watch run
```

Health check: http://localhost:5101/healthstatus

### 3. Frontend Setup

#### Back Office (Admin)
```bash
cd frontend/apps/bo

# Install dependencies (first time only)
pnpm install

# Run development server (port 3000)
pnpm dev
```

#### Front Office (End Users)
```bash
cd frontend/apps/fo

# Install dependencies (first time only)
pnpm install

# Run development server (port 3001)
pnpm dev
```

### 4. Mobile Setup

```bash
cd mobile/pcf_mobile

# Install dependencies
flutter pub get

# Run on Chrome (Web)
flutter run -d chrome --web-browser-flag --disable-web-security \
  --dart-define=API_BASE_URL=http://localhost:5101

# Run on macOS Desktop
flutter run -d macos --dart-define=API_BASE_URL=http://localhost:5101

# Run on Android/iOS device
flutter run --dart-define=API_BASE_URL=http://YOUR_IP:5101
```

**VS Code Debugging:** Pre-configured launch configurations available in `.vscode/launch.json`

## Development Workflow

### Multi-Service Development (Recommended)

Run all services simultaneously in separate terminals:

```bash
# Terminal 1: Backend API
cd backend/PCF.API && dotnet run dev

# Terminal 2: Back Office
cd frontend/apps/bo && pnpm dev

# Terminal 3: Front Office
cd frontend/apps/fo && pnpm dev

# Terminal 4: Mobile App
cd mobile/pcf_mobile && flutter run -d chrome
```

### Backend Commands

```bash
# Build solution
dotnet build pcf.sln

# Run tests
dotnet test

# Database migrations
dotnet ef migrations add MigrationName
dotnet ef database update
dotnet ef migrations remove
dotnet ef database drop
```

### Frontend Commands

```bash
# Type checking
pnpm type-check

# Linting
pnpm lint

# Format code
pnpm format

# Build for production
pnpm build

# Start production server
pnpm start
```

### Mobile Commands

```bash
# Run tests
flutter test

# Analyze code
flutter analyze

# Build for platforms
flutter build apk          # Android
flutter build ios          # iOS
flutter build web          # Web
flutter build macos        # macOS Desktop
```

## Business Flow (ขั้นตอนการทำงาน)

1. **Customer Order Reception** - รับคำสั่งซื้อจากลูกค้า (รายวัน/รายรอบ)
2. **Automatic PR Generation** - คำนวณความต้องการและสร้าง Purchase Requisition อัตโนมัติ
3. **Purchase Order Creation** - แปลง PR เป็น PO ส่งให้ Supplier
4. **Goods Receipt & Inventory** - รับสินค้าเข้าคลังพร้อมจัดการต้นทุน (FIFO/AVG)
5. **Delivery Distribution** - จัดกระจายตามลูกค้าแบ่งเป็นรอบส่ง
6. **Reporting & Export** - ออกรายงานแบบ Matrix (สินค้า × ลูกค้า)

## Architecture Highlights

### Backend
- **Clean Architecture** with multi-project structure
- **CQRS Pattern** for scalable read/write separation
- **Domain Events** for loose coupling
- **Repository Pattern** with Specification pattern
- **Database-First** approach (SQL schema in `dbscript/` is source of truth)
- **Automatic Migrations** with graceful failure handling

### Frontend
- **Feature-Based Architecture** (orders, inventory, reports, master)
- **Server Components** for better performance
- **Type-Safe API** integration with backend
- **React Query** for data fetching and caching
- **Internationalization** (Thai/English) with next-intl

### Mobile
- **Clean Architecture** with offline-first design
- **Three Operation Modes:** Hybrid, Online Only, Offline Only
- **Automatic Synchronization** with conflict resolution
- **Multi-Language Support** (Thai/English)
- **Dynamic Theming** with persistent preferences
- **Health Monitoring** with real-time backend status

## Database

### PostgreSQL Scripts Convention
```
Format: PCF-{version}-{component}-{type}-{sequence}.sql
Types: ddl, dcl, fnc, trg, dml
Example: PCF-001-010000_0001-01-ddl-01.sql
```

### Key Generation System
Sophisticated multi-table key generation with:
- Custom format support with placeholders
- Reset periods (year, month, week, day, none)
- Parent-child relationship tracking
- Running number management

## Documentation

- **[CLAUDE.md](CLAUDE.md)** - Complete project architecture and development guide
- **[TECHNICAL.md](TECHNICAL.md)** - Detailed technical documentation and patterns
- **Backend:** [backend/README.md](backend/README.md)
- **Frontend:** [frontend/README.md](frontend/README.md)
- **Mobile:** [mobile/pcf_mobile/README.md](mobile/pcf_mobile/README.md)

## Health Monitoring

All tiers include comprehensive health monitoring:

- **Backend:** `/healthstatus` endpoint (application + database health)
- **Frontend:** Server status indicators
- **Mobile:** Real-time connection monitoring with visual feedback

## Port Configuration

| Service | Port | URL |
|---------|------|-----|
| Backend API | 5101 | http://localhost:5101 |
| Back Office | 3000 | http://localhost:3000 |
| Front Office | 3001 | http://localhost:3001 |
| PostgreSQL | ตามที่ตั้งค่า | ดูจาก Connection String |

## Development Tools

- **VS Code Workspace:** `pcf.code-workspace`
- **Launch Configurations:** `.vscode/launch.json` (Backend + Mobile debugging)
- **Tasks:** `.vscode/tasks.json` (Flutter analyze, test, clean)
- **Hot Reload:** All platforms support hot reload for rapid development

## Contributing

This is a private project. For internal development guidelines, please refer to [CLAUDE.md](CLAUDE.md).

## License

Copyright © 2025 ProcureFresh Team. All rights reserved.

---

**Built with:** .NET 9.0 • Next.js 14 • Flutter 3 • PostgreSQL 15 • TypeScript 5

**Architecture:** Clean Architecture • CQRS • Domain-Driven Design • Offline-First
