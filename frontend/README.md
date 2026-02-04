# PCF Frontend (ProcureFresh)

Modern Next.js 14+ frontend applications with TypeScript, following Feature-Based Architecture.

## Architecture

This is a monorepo structure using **pnpm workspaces**:

```
apps/
  bo/    -> Back Office Application (Admin)
  fo/   -> Front Office Application (End Users)

packages/
  ui/            -> Shared UI Components
  types/         -> Shared TypeScript Types
  utils/         -> Shared Utilities
```

## Applications

### Back Office (Admin)
Full-featured admin application for managing:
- **Orders**: Customer Orders, Purchase Requisitions, Purchase Orders, Deliveries
- **Inventory**: Products, Stock, Warehouses
- **Reports**: Order Matrix, Stock Reports, Delivery Schedules
- **Master Data**: Customers, Suppliers, UOMs, Locations
- **Settings**: Users, Roles, System Configuration

### Front Office (End Users)
Customer-facing application for:
- **Orders**: View and create orders
- **Products**: Browse product catalog
- **Cart**: Shopping cart functionality
- **Profile**: User profile management

## Technology Stack

### Core
- **Next.js 14+** - React framework with App Router
- **TypeScript 5+** - Type safety
- **React 18+** - UI library

### State Management
- **TanStack Query** - Server state management
- **Zustand** - Client state management

### UI
- **Tailwind CSS** - Utility-first CSS
- **shadcn/ui** - Headless UI components
- **Lucide React** - Icons

### Forms & Validation
- **React Hook Form** - Form handling
- **Zod** - Schema validation

### Data & Visualization
- **TanStack Table** - Advanced data tables
- **Recharts** - Charts and graphs

### Internationalization
- **next-intl** - i18n for Thai/English

## Development

### Prerequisites
- Node.js 18+
- pnpm 8+

### Setup

```bash
# Install dependencies
pnpm install

# Development
pnpm dev

# Build
pnpm build

# Type checking
pnpm type-check

# Linting
pnpm lint
```

### Environment Variables

Create `.env.local` in each app:

```bash
# Backend API URL
NEXT_PUBLIC_API_URL=http://localhost:5101

# App Configuration
NEXT_PUBLIC_APP_NAME=ProcureFresh
NEXT_PUBLIC_DEFAULT_LOCALE=th
```

## Project Structure

### Feature-Based Organization

Each feature is self-contained with:
- **components/** - UI components
- **hooks/** - React hooks (React Query, custom hooks)
- **api/** - API client functions
- **types/** - TypeScript types
- **schemas/** - Zod validation schemas

Example:
```
features/orders/
  ├── components/
  │   ├── customer-order-form.tsx
  │   ├── customer-order-list.tsx
  │   └── customer-order-detail.tsx
  ├── hooks/
  │   └── use-customer-orders.ts
  ├── api/
  │   └── customer-orders.api.ts
  ├── types/
  │   └── customer-order.types.ts
  └── schemas/
      └── customer-order.schema.ts
```

### App Router

Next.js 14+ uses file-based routing with:
- **Route Groups**: `(auth)`, `(dashboard)`
- **Dynamic Routes**: `[id]`
- **Server Components**: Default for better performance
- **Client Components**: When needed (`'use client'`)

## Key Patterns

- **Feature-Based Architecture**: Self-contained feature modules
- **Type Safety**: TypeScript + Zod schemas
- **Server Components**: Default to Server Components
- **React Query**: Automatic caching and revalidation
- **Shared Packages**: Code reuse between apps

## Documentation

See [TECHNICAL.md](../TECHNICAL.md#recommended-frontend-structure) for detailed architecture documentation.
