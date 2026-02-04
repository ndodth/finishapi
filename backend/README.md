# PCF Backend (ProcureFresh)

Clean Architecture backend built with .NET 9.0, following CQRS and DDD principles.

## Architecture

This solution follows **Clean Architecture** with **Domain-Driven Design (DDD)** principles:

```
PCF.API           -> API Layer (Endpoints, Middleware, SignalR)
PCF.Application   -> Use Cases (CQRS Commands/Queries, DTOs)
PCF.Domain        -> Business Logic (Entities, Domain Services, Events)
PCF.Infrastructure -> Data Access (EF Core, Repositories, External Services)
PCF.Shared        -> Shared Code (Constants, DTOs, Utilities)
```

## Projects

### PCF.API
- **Endpoints**: Minimal API endpoints organized by feature
- **Middleware**: Global error handling, request logging, sync conflict detection
- **Hubs**: SignalR hubs for real-time communication
- **Filters**: Validation, version conflict detection

### PCF.Application
- **Commands**: Write operations (Create, Update, Delete, Sync)
- **Queries**: Read operations (Get, List, Search)
- **DTOs**: Data Transfer Objects
- **Behaviors**: MediatR behaviors (Validation, Logging, Transaction)

### PCF.Domain
- **Entities**: Aggregate roots and entities
- **Value Objects**: Immutable value objects
- **Domain Events**: Event-driven architecture
- **Domain Services**: Business logic services
- **Specifications**: Query specifications

### PCF.Infrastructure
- **Data**: EF Core DbContext, configurations, interceptors
- **Repositories**: Repository implementations
- **Services**: Infrastructure services
- **BackgroundJobs**: Hangfire jobs

### PCF.Shared
- **Constants**: Shared constants
- **DTOs**: Shared DTOs
- **Utilities**: Shared utilities

## Development

### Prerequisites
- .NET 9.0 SDK
- PostgreSQL 14+
- Docker (optional, for database)

### Setup

```bash
# Restore dependencies
dotnet restore

# Build solution
dotnet build

# Run API
cd PCF.API
dotnet run dev

# Run migrations
dotnet ef database update
```

### Database

```bash
# Using Docker
docker-compose -f docker-compose.dev.yml up -d

# Connection string
Host=localhost;Database=pcfdb;Username=pcfapp;Password=your_password
```

## Key Patterns

- **CQRS**: Separate Commands and Queries
- **Repository Pattern**: Abstract data access
- **Specification Pattern**: Reusable query logic
- **Domain Events**: Loose coupling
- **Clean Architecture**: Dependency inversion

## Documentation

See [TECHNICAL.md](../TECHNICAL.md#recommended-backend-structure) for detailed architecture documentation.
