# PCF Back Office (BO)

Back Office application for ProcureFresh administrators.

## Features

- **Orders Management**: Purchase Orders, Sales Orders
- **Inventory Management**: Products, Stock, Warehouses
- **Reports**: Business analytics and reports
- **Master Data**: Customers, Suppliers, UOM, Locations
- **Settings**: User management, System configuration

## Technology Stack

- Next.js 14+
- React 18+
- TypeScript
- TanStack Query (React Query)
- Zustand (State Management)
- React Hook Form + Zod
- next-intl (i18n - Thai/English)
- Tailwind CSS
- shadcn/ui

## Development

```bash
# Install dependencies
pnpm install

# Run development server (http://localhost:3000)
pnpm dev

# Build for production
pnpm build

# Type check
pnpm type-check

# Lint
pnpm lint
```

## Project Structure

```
src/
├── app/                    # Next.js App Router
│   ├── (auth)/            # Authentication pages
│   ├── (dashboard)/       # Main app pages
│   ├── layout.tsx
│   └── page.tsx
├── components/            # React components
├── features/              # Feature-based modules
│   ├── orders/
│   ├── inventory/
│   ├── reports/
│   └── master/
├── lib/                   # Utilities and configs
└── types/                 # TypeScript types
```

## Environment Variables

Create `.env.local`:

```env
NEXT_PUBLIC_API_URL=http://localhost:5101
NEXT_PUBLIC_APP_NAME=PCF Back Office
NEXT_PUBLIC_DEFAULT_LOCALE=th
```
