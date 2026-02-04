# Project Structure

This document describes the detailed structure of all ProcureFresh components.

## Table of Contents
- [Backend Service Architecture](#backend-service-architecture)
- [Frontend Application Architecture](#frontend-application-architecture)
- [Mobile App Architecture](#mobile-app-architecture)
- [Database Script Convention](#database-script-convention)

## Backend Service Architecture

The backend follows **Clean Architecture with Domain-Driven Design (DDD)** principles, organized into multiple projects.

### Multi-Project Structure

```
backend/
├── PCF.API/                # API Layer (Endpoints, Middleware, Program.cs)
├── PCF.Application/        # Use Cases (CQRS Commands/Queries, DTOs, Sync Services)
├── PCF.Domain/             # Business Logic (Entities, Domain Services, Events)
├── PCF.Infrastructure/     # Data Access (EF Core, Repositories, External Services)
├── PCF.Shared/             # Shared Code (Constants, Utilities)
└── PCF.sln                 # Solution file
```

### Project Responsibilities

#### PCF.API - API Layer
**Purpose:** HTTP endpoints, middleware, and application entry point

```
PCF.API/
├── Endpoints/              # Minimal API endpoints
│   ├── AuthEndpoints.cs
│   ├── ProductEndpoints.cs
│   ├── OrderEndpoints.cs
│   └── ...
├── Middleware/             # HTTP middleware
│   ├── ExceptionMiddleware.cs
│   └── AuthenticationMiddleware.cs
├── SignalR/               # Real-time hubs (if needed)
│   └── SyncHub.cs
├── Program.cs             # Application entry point
├── appsettings.json       # Configuration
└── Properties/
    └── launchSettings.json
```

#### PCF.Application - Use Cases
**Purpose:** CQRS commands/queries, DTOs, application services

```
PCF.Application/
├── Auth/
│   ├── Commands/
│   │   ├── LoginCommand.cs
│   │   ├── LoginCommandHandler.cs
│   │   ├── RegisterCommand.cs
│   │   └── RegisterCommandHandler.cs
│   ├── Queries/
│   │   ├── GetUserByIdQuery.cs
│   │   └── GetUserByIdQueryHandler.cs
│   └── DTOs/
│       ├── LoginDto.cs
│       └── UserDto.cs
├── Products/
│   ├── Commands/
│   ├── Queries/
│   └── DTOs/
└── Common/
    ├── Interfaces/
    └── Behaviors/
```

#### PCF.Domain - Business Logic
**Purpose:** Core business entities, domain events, domain services

```
PCF.Domain/
├── Entities/
│   ├── User.cs
│   ├── Product.cs
│   ├── Order.cs
│   └── BaseEntity.cs
├── ValueObjects/
│   └── Money.cs
├── Enums/
│   ├── OrderStatus.cs
│   └── StockMoveType.cs
├── Events/
│   ├── OrderCreatedEvent.cs
│   └── ProductUpdatedEvent.cs
└── Services/
    └── PricingService.cs
```

#### PCF.Infrastructure - Data Access
**Purpose:** Database context, repositories, external service integrations

```
PCF.Infrastructure/
├── Persistence/
│   ├── ProcureFreshDbContext.cs
│   ├── Configurations/
│   │   ├── UserConfiguration.cs
│   │   ├── ProductConfiguration.cs
│   │   └── ...
│   └── Migrations/
├── Repositories/
│   ├── UserRepository.cs
│   └── ProductRepository.cs
├── Services/
│   ├── JwtService.cs
│   ├── PasswordHasher.cs
│   └── EmailService.cs
└── External/
    └── PaymentGateway.cs
```

#### PCF.Shared - Shared Code
**Purpose:** Constants, utilities, extensions shared across projects

```
PCF.Shared/
├── Constants/
│   └── AppConstants.cs
├── Extensions/
│   └── StringExtensions.cs
└── Utilities/
    └── DateTimeHelper.cs
```

> 📘 **See**: [Recommended Backend Structure](TECHNICAL.md#recommended-backend-structure) in TECHNICAL.md for complete CQRS patterns, sync architecture, and API design details

## Frontend Application Architecture

The frontend follows **Feature-Based Architecture** with Next.js App Router and monorepo structure.

### Monorepo Structure

```
frontend/
├── apps/
│   ├── bo/                 # Back Office App (Admin) - port 3000
│   │   ├── src/
│   │   │   ├── app/        # Next.js App Router
│   │   │   │   ├── (auth)/
│   │   │   │   │   └── login/
│   │   │   │   ├── (dashboard)/
│   │   │   │   │   ├── orders/
│   │   │   │   │   ├── inventory/
│   │   │   │   │   ├── reports/
│   │   │   │   │   └── master/
│   │   │   │   ├── layout.tsx
│   │   │   │   └── page.tsx
│   │   │   ├── components/
│   │   │   │   ├── ui/          # shadcn/ui components
│   │   │   │   ├── forms/
│   │   │   │   ├── tables/
│   │   │   │   └── layouts/
│   │   │   ├── lib/
│   │   │   │   ├── api.ts       # API client
│   │   │   │   ├── auth.ts      # Auth utilities
│   │   │   │   └── utils.ts
│   │   │   ├── hooks/
│   │   │   │   └── useAuth.ts
│   │   │   └── types/
│   │   │       └── index.ts
│   │   ├── public/
│   │   ├── next.config.js
│   │   ├── tailwind.config.ts
│   │   ├── tsconfig.json
│   │   └── package.json
│   │
│   └── fo/                 # Front Office App (End Users) - port 3001
│       └── [Same structure as bo/]
│
├── packages/
│   ├── types/              # Shared TypeScript types
│   │   ├── src/
│   │   │   ├── api.ts
│   │   │   ├── models.ts
│   │   │   └── index.ts
│   │   ├── tsconfig.json
│   │   └── package.json
│   │
│   ├── ui/                 # Shared UI components
│   │   ├── src/
│   │   │   ├── Button.tsx
│   │   │   ├── Input.tsx
│   │   │   └── index.ts
│   │   ├── tsconfig.json
│   │   └── package.json
│   │
│   └── utils/              # Shared utilities
│       ├── src/
│       │   ├── format.ts
│       │   ├── validation.ts
│       │   └── index.ts
│       ├── tsconfig.json
│       └── package.json
│
├── package.json            # Root package with workspace scripts
├── pnpm-workspace.yaml     # pnpm workspace configuration
├── tsconfig.json           # Base TypeScript config
└── .eslintrc.js           # Shared ESLint config
```

### Feature-Based Organization

Each feature follows a consistent structure:

```
app/(dashboard)/orders/
├── page.tsx                    # List view (Server Component)
├── [id]/
│   ├── page.tsx               # Detail view (Server Component)
│   └── edit/
│       └── page.tsx           # Edit form (Client Component)
├── new/
│   └── page.tsx               # Create form (Client Component)
├── components/
│   ├── OrderTable.tsx
│   ├── OrderForm.tsx
│   └── OrderFilters.tsx
├── hooks/
│   └── useOrders.ts           # React Query hooks
└── types.ts                   # Feature-specific types
```

### Key Features

- **Feature-based organization** - Self-contained modules (orders, inventory, reports, master)
- **Type-safe API integration** - Full TypeScript coverage with Zod validation
- **Server Components** - Default to Server Components for better performance
- **React Query** - Data fetching, caching, and state management
- **shadcn/ui** - Consistent, accessible UI components
- **Internationalization** - Thai/English support with next-intl

> 📘 **See**: [Recommended Frontend Structure](TECHNICAL.md#recommended-frontend-structure) in TECHNICAL.md for API integration, form handling, and i18n setup

## Mobile App Architecture

The mobile app follows **Clean Architecture with Offline Support** using Flutter.

### Complete Directory Structure

```
mobile/pcf_mobile/
├── lib/
│   ├── core/                           # Core functionality
│   │   ├── config/                     # Configuration management
│   │   │   ├── app_config.dart         # App-wide settings
│   │   │   ├── mode_config.dart        # Operation mode configuration
│   │   │   ├── env_config.dart         # Environment variables
│   │   │   ├── theme_config.dart       # Theme settings
│   │   │   └── api_config.dart         # API endpoints
│   │   │
│   │   ├── database/                   # Local database (SQLite)
│   │   │   ├── app_database.dart       # Database instance
│   │   │   ├── database_config.dart    # DB configuration
│   │   │   └── tables/                 # Table definitions
│   │   │       ├── product_table.dart
│   │   │       ├── order_table.dart
│   │   │       └── sync_queue_table.dart
│   │   │
│   │   ├── network/                    # Network layer
│   │   │   ├── api_client.dart         # HTTP client wrapper
│   │   │   ├── network_info.dart       # Connectivity info
│   │   │   └── connection_monitor.dart # Connection state monitoring
│   │   │
│   │   ├── sync/                       # Synchronization engine
│   │   │   ├── sync_manager.dart       # Manages sync operations
│   │   │   ├── sync_scheduler.dart     # Background sync scheduling
│   │   │   ├── conflict_resolver.dart  # Handles data conflicts
│   │   │   └── sync_status.dart        # Sync state tracking
│   │   │
│   │   ├── mode/                       # Operation mode management
│   │   │   ├── operation_mode.dart     # Mode enums and definitions
│   │   │   ├── mode_manager.dart       # Mode switching logic
│   │   │   └── mode_validator.dart     # Mode requirement validation
│   │   │
│   │   ├── cache/                      # Cache management
│   │   │   └── cache_manager.dart      # Cache policies
│   │   │
│   │   ├── storage/                    # Storage abstraction
│   │   │   ├── storage_service.dart    # Storage interface
│   │   │   └── secure_storage.dart     # Secure storage
│   │   │
│   │   ├── errors/                     # Error handling
│   │   │   ├── exceptions.dart         # Custom exceptions
│   │   │   ├── failures.dart           # Failure types
│   │   │   └── error_handler.dart      # Global error handler
│   │   │
│   │   └── utils/                      # Utilities
│   │       ├── logger.dart             # Logging (sends to backend)
│   │       ├── validators.dart         # Input validation
│   │       └── formatters.dart         # Data formatting
│   │
│   ├── constants/                      # App constants
│   │   ├── api_endpoints.dart          # API endpoint paths
│   │   ├── app_constants.dart          # General constants
│   │   ├── asset_paths.dart            # Asset file paths
│   │   ├── storage_keys.dart           # SharedPreferences keys
│   │   └── mode_constants.dart         # Mode-related constants
│   │
│   ├── routes/                         # Navigation/Routing
│   │   ├── app_router.dart             # Route configuration
│   │   ├── route_names.dart            # Route name constants
│   │   └── route_guards.dart           # Route protection
│   │
│   ├── data/                           # Data layer
│   │   ├── datasources/
│   │   │   ├── local/                  # Local data sources
│   │   │   │   ├── product_local_datasource.dart
│   │   │   │   ├── order_local_datasource.dart
│   │   │   │   ├── sync_queue_datasource.dart
│   │   │   │   └── config_datasource.dart
│   │   │   │
│   │   │   └── remote/                 # Remote data sources
│   │   │       ├── product_remote_datasource.dart
│   │   │       ├── order_remote_datasource.dart
│   │   │       └── config_remote_datasource.dart
│   │   │
│   │   ├── models/                     # Data models
│   │   │   ├── base_model.dart         # Base model with sync metadata
│   │   │   ├── product_model.dart      # Product data model
│   │   │   ├── order_model.dart        # Order data model
│   │   │   ├── sync_metadata.dart      # Sync tracking metadata
│   │   │   └── mode_config_model.dart  # Mode configuration model
│   │   │
│   │   └── repositories/               # Repository implementations
│   │       ├── product_repository_impl.dart
│   │       ├── order_repository_impl.dart
│   │       └── config_repository_impl.dart
│   │
│   ├── domain/                         # Business logic layer
│   │   ├── entities/                   # Business entities
│   │   │   ├── product.dart
│   │   │   ├── order.dart
│   │   │   ├── sync_info.dart
│   │   │   └── mode_config.dart
│   │   │
│   │   ├── repositories/               # Repository interfaces
│   │   │   ├── product_repository.dart
│   │   │   ├── order_repository.dart
│   │   │   └── config_repository.dart
│   │   │
│   │   └── usecases/                   # Use cases (business operations)
│   │       ├── products/
│   │       │   ├── get_products.dart
│   │       │   ├── create_product.dart
│   │       │   └── sync_products.dart
│   │       ├── orders/
│   │       │   ├── get_orders.dart
│   │       │   └── create_order.dart
│   │       └── config/
│   │           ├── get_mode_config.dart
│   │           └── update_mode_config.dart
│   │
│   ├── presentation/                   # UI layer
│   │   ├── providers/                  # State management (Provider pattern)
│   │   │   ├── language_provider.dart
│   │   │   ├── theme_provider.dart
│   │   │   ├── connectivity_provider.dart
│   │   │   ├── sync_provider.dart
│   │   │   ├── mode_provider.dart      # Operation mode state
│   │   │   ├── auth_provider.dart
│   │   │   ├── product_provider.dart
│   │   │   └── order_provider.dart
│   │   │
│   │   ├── screens/                    # UI screens
│   │   │   ├── splash_screen.dart
│   │   │   ├── welcome_screen.dart
│   │   │   ├── home_screen.dart
│   │   │   ├── auth/
│   │   │   │   ├── login_screen.dart
│   │   │   │   └── register_screen.dart
│   │   │   ├── products/
│   │   │   │   ├── product_list_screen.dart
│   │   │   │   ├── product_detail_screen.dart
│   │   │   │   └── product_form_screen.dart
│   │   │   ├── orders/
│   │   │   │   ├── order_list_screen.dart
│   │   │   │   └── order_detail_screen.dart
│   │   │   └── settings/
│   │   │       ├── settings_screen.dart
│   │   │       └── mode_settings_screen.dart
│   │   │
│   │   └── widgets/                    # Reusable components
│   │       ├── common/
│   │       │   ├── app_button.dart
│   │       │   ├── app_text_field.dart
│   │       │   ├── loading_indicator.dart
│   │       │   └── error_widget.dart
│   │       ├── language_selector.dart
│   │       ├── theme_selector.dart
│   │       ├── connectivity_banner.dart
│   │       ├── sync_indicator.dart
│   │       ├── offline_badge.dart
│   │       ├── mode_indicator.dart     # Shows current operation mode
│   │       └── status_footer.dart
│   │
│   ├── l10n/                           # Localization
│   │   ├── app_localizations.dart
│   │   ├── app_localizations_en.dart
│   │   └── app_localizations_th.dart
│   │
│   └── main.dart                       # App entry point
│
├── test/                               # Tests
│   ├── unit/
│   │   ├── core/
│   │   ├── data/
│   │   └── domain/
│   ├── widget/
│   │   └── presentation/
│   └── integration/
│       └── app_test.dart
│
├── assets/                             # Static assets
│   ├── images/
│   ├── fonts/
│   └── icons/
│
├── .env                                # Environment variables
├── .vscode/                            # VS Code debugging config
│   └── launch.json
├── pubspec.yaml                        # Dependencies
└── README.md
```

### Architecture Layers

#### Core Layer
- **Configuration**: App settings, environment, themes, API endpoints
- **Database**: SQLite setup and table definitions
- **Network**: HTTP client, connectivity monitoring
- **Sync**: Synchronization engine, conflict resolution
- **Mode**: Operation mode management (Hybrid, Online, Offline)
- **Storage**: Persistent and secure storage abstractions
- **Error Handling**: Exceptions, failures, error handlers
- **Utilities**: Logging, validation, formatting

#### Data Layer
- **Data Sources**: Separate local (SQLite) and remote (API) data sources
- **Models**: JSON-serializable data models
- **Repositories**: Implementation of domain repository interfaces

#### Domain Layer
- **Entities**: Core business objects
- **Repositories**: Repository interfaces (implemented in Data layer)
- **Use Cases**: Business logic operations

#### Presentation Layer
- **Providers**: State management using Provider pattern
- **Screens**: Full-page UI components
- **Widgets**: Reusable UI components

## Database Script Convention

Database scripts follow a strict naming and organization convention.

### Directory Structure

```
dbscript/
├── PCF-001-010000_0001-01-ddl-01.sql
├── PCF-001-010000_0001-02-ddl-02.sql
├── PCF-001-010000_0002-01-fnc-01.sql
├── PCF-001-010000_0003-01-trg-01.sql
└── PCF-001-010000_0004-01-dml-01.sql
```

### Naming Convention

**Format:** `PCF-{version}-{component}-{type}-{sequence}.sql`

**Components:**
- `PCF` - Project prefix
- `{version}` - Version number (001, 002, 003, ...)
- `{component}` - Component code (010000_0001, 010000_0002, ...)
- `{type}` - Script type (ddl, dcl, fnc, trg, dml)
- `{sequence}` - Sequence number (01, 02, 03, ...)

### Script Types

| Type | Description | Example |
|------|-------------|---------|
| `ddl` | Data Definition Language (CREATE, ALTER, DROP) | Table creation, schema changes |
| `dcl` | Data Control Language (GRANT, REVOKE) | Permissions, roles |
| `fnc` | Functions | Stored functions, procedures |
| `trg` | Triggers | Database triggers |
| `dml` | Data Manipulation Language (INSERT, UPDATE) | Seed data, initial values |

### Examples

```
PCF-001-010000_0001-01-ddl-01.sql  # First DDL script for component 010000_0001
PCF-001-010000_0001-02-ddl-02.sql  # Second DDL script for same component
PCF-001-010000_0002-01-fnc-01.sql  # First function for component 010000_0002
PCF-001-010000_0003-01-trg-01.sql  # First trigger for component 010000_0003
PCF-001-010000_0004-01-dml-01.sql  # First DML for component 010000_0004
```

### Best Practices

1. **Sequential Execution**: Scripts should be executed in alphabetical order
2. **Idempotent Scripts**: Use `IF NOT EXISTS` or similar guards when possible
3. **Version Control**: Never modify existing scripts; create new versions instead
4. **Documentation**: Include comments explaining purpose and changes
5. **Transactions**: Wrap DDL/DML in transactions where supported

### Script Template

```sql
-- PCF-{version}-{component}-{type}-{sequence}.sql
-- Description: Brief description of what this script does
-- Author: Your Name
-- Date: YYYY-MM-DD
-- Dependencies: List any dependent scripts

BEGIN;

-- Your SQL code here

COMMIT;
```

## Additional Resources

- [CLAUDE.md](CLAUDE.md) - Architectural requirements and guidelines
- [TECHNICAL.md](TECHNICAL.md) - Detailed technical implementation
- [DEVELOPMENT.md](DEVELOPMENT.md) - Development commands and workflows
- [DATABASE.md](DATABASE.md) - Database setup and configuration
