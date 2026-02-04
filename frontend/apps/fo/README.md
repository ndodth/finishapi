# PCF Front Office (FO)

Front Office application for ProcureFresh customers.

## Features

- **Order Placement**: Customer order management
- **Product Catalog**: Browse and search products
- **Order Tracking**: Track order status
- **Profile Management**: Customer information

## Technology Stack

- Next.js 15+
- React 19+
- TypeScript
- Tailwind CSS

## Development

```bash
# Install dependencies
pnpm install

# Run development server (http://localhost:3001)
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
│   ├── layout.tsx
│   └── page.tsx
├── components/            # React components
├── lib/                   # Utilities and configs
└── types/                 # TypeScript types
```

## Environment Variables

Create `.env.local`:

```env
NEXT_PUBLIC_API_URL=http://localhost:5101
NEXT_PUBLIC_APP_NAME=PCF Front Office
NEXT_PUBLIC_DEFAULT_LOCALE=th
```
