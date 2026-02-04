# Development Guide

This guide provides all the commands and workflows needed for developing ProcureFresh.

## Table of Contents
- [Development Commands](#development-commands)
- [VS Code Debugging](#vs-code-debugging)
- [Development Workflow](#development-workflow)
- [Environment Configuration](#environment-configuration)

## Development Commands

### Backend (.NET API)

#### Basic Commands
```bash
# Navigate to backend directory
cd backend/PCF.API

# Run in development mode (using launchSettings.json)
dotnet run dev

# Run with specific URL (production mode)
dotnet run --urls="http://localhost:5101"

# Watch mode (auto-reload on changes)
dotnet watch run

# Build solution
dotnet build procurefresh.sln
```

#### Entity Framework Core Commands
```bash
# Create a new migration
dotnet ef migrations add MigrationName

# Apply migrations to database
dotnet ef database update

# Remove last migration
dotnet ef migrations remove

# Drop the database
dotnet ef database drop
```

### Frontend Applications (Next.js)

Both `frontend/apps/bo/` (port 3000) and `frontend/apps/fo/` (port 3001) use the same commands:

```bash
# Install dependencies
pnpm install

# Development server
pnpm dev

# Build for production
pnpm build

# Start production server
pnpm start

# Type checking
pnpm type-check

# Linting
pnpm lint

# Format code
pnpm format
```

### Mobile Application (Flutter)

```bash
# Navigate to mobile directory
cd mobile/pcf_mobile

# Install dependencies
flutter pub get

# Run on Chrome (for web development)
flutter run -d chrome --web-browser-flag --disable-web-security --dart-define=API_BASE_URL=http://localhost:5101

# Run on macOS desktop
flutter run -d macos --dart-define=API_BASE_URL=http://localhost:5101

# Run tests
flutter test

# Analyze code
flutter analyze

# Build for platforms
flutter build apk      # Android
flutter build ios      # iOS
flutter build macos    # macOS desktop
```

## VS Code Debugging

> 📘 **See**: [DEBUGGING_GUIDE.md](DEBUGGING_GUIDE.md) for comprehensive debugging guide with examples and troubleshooting

### Pre-configured Debugging Environments

All debugging configurations are defined in `.vscode/launch.json`:

#### Backend (.NET)
- **`.NET: Launch Backend API (Debug)`** - Launch with debugger attached
- **`.NET: Attach to Backend API`** - Attach to running process
- **`.NET: Launch Backend with Watch`** - Auto-reload on file changes

#### Frontend (Next.js)
- **`Next.js BO: Server (Debug)`** - Debug Back Office server-side (port 3000)
- **`Next.js BO: Client (Chrome)`** - Debug Back Office client-side in Chrome
- **`Next.js FO: Server (Debug)`** - Debug Front Office server-side (port 3001)
- **`Next.js FO: Client (Chrome)`** - Debug Front Office client-side in Chrome

#### Mobile (Flutter)
- **`PCF Mobile - Chrome (Debug)`** - Web debugging with CORS disabled
- **`PCF Mobile - Desktop (macOS)`** - macOS desktop app debugging
- **`PCF Mobile - Mobile Device`** - Physical device debugging

#### Full Stack Compound Configurations
- **`Full Stack: Backend + BO Frontend`** - Debug .NET + Back Office simultaneously
- **`Full Stack: Backend + FO Frontend`** - Debug .NET + Front Office simultaneously
- **`Full Stack: Backend + Both Frontends`** - Debug .NET + BO + FO
- **`Full Stack: All (Backend + BO + FO + Mobile)`** - Debug all services at once

### VS Code Tasks

All tasks are defined in `.vscode/tasks.json`:

#### Backend Tasks
- **Start Backend API** - Launches .NET backend with `dotnet run dev`
- **Stop Backend API** - Terminates backend processes

#### Frontend Tasks
- **Start Frontend BO** - Launches Back Office dev server (port 3000)
- **Start Frontend FO** - Launches Front Office dev server (port 3001)
- **Stop Frontend Servers** - Terminates all Next.js processes
- **Install Frontend Dependencies** - Run `pnpm install` in frontend workspace

#### Mobile Tasks
- **Flutter: Analyze** - Run `flutter analyze`
- **Flutter: Test** - Run `flutter test`
- **Flutter: Clean & Get** - Clean and reinstall dependencies

## Development Workflow

### Multi-Service Development

Run all services simultaneously in separate terminals:

```bash
# Terminal 1: Backend API (port 5101)
cd backend/PCF.API && dotnet run dev

# Terminal 2: Back Office (port 3000)
cd frontend/apps/bo && pnpm dev

# Terminal 3: Front Office (port 3001)
cd frontend/apps/fo && pnpm dev

# Terminal 4: Mobile App (Chrome for web debugging)
cd mobile/pcf_mobile && flutter run -d chrome
```

### Using VS Code Compound Configurations

Instead of managing multiple terminals, use VS Code's compound debugging configurations:

1. Open VS Code Debug panel (Cmd/Ctrl + Shift + D)
2. Select desired compound configuration from dropdown
3. Press F5 or click "Start Debugging"

**Recommended for daily development:**
- `Full Stack: Backend + BO Frontend` - For admin/management features
- `Full Stack: Backend + FO Frontend` - For end-user features
- `Full Stack: All (Backend + BO + FO + Mobile)` - For cross-platform testing

## Environment Configuration

### Backend (.NET)

Environment configuration in `backend/PCF.API/appsettings.json` and `appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=pcfdb;Username=pcfapp;Password=yourpassword"
  },
  "Jwt": {
    "Secret": "your-secret-key",
    "Issuer": "ProcureFresh",
    "Audience": "ProcureFresh",
    "ExpirationMinutes": 60
  }
}
```

Launch settings in `backend/PCF.API/Properties/launchSettings.json`:
- Development profile uses `http://localhost:5101`
- Environment variables and launch URLs configured per profile

### Frontend (Next.js)

Create `.env.local` in both `frontend/apps/bo/` and `frontend/apps/fo/`:

```bash
# API Configuration
NEXT_PUBLIC_API_URL=http://localhost:5101

# Environment
NODE_ENV=development
```

### Mobile (Flutter)

The mobile app uses platform-specific environment handling:

#### For Web (Chrome debugging)
Uses `--dart-define` flags in VS Code launch configuration (`.vscode/launch.json`)

#### For Mobile/Desktop
Create `.env` file in `mobile/pcf_mobile/`:

```bash
# API Configuration
API_BASE_URL=http://localhost:5101
API_TIMEOUT=10000

# Health Check
HEALTH_CHECK_INTERVAL=30000

# Environment
ENVIRONMENT=development
```

### Docker Development Environment

Start PostgreSQL and other services using Docker Compose:

```bash
# Start all services in background
docker-compose -f docker-compose.dev.yml up -d

# View logs
docker-compose -f docker-compose.dev.yml logs -f

# Stop all services
docker-compose -f docker-compose.dev.yml down

# Stop and remove volumes (WARNING: deletes data)
docker-compose -f docker-compose.dev.yml down -v
```

## Port Reference

| Service | Port | URL |
|---------|------|-----|
| Backend API | 5101 | http://localhost:5101 |
| Back Office (BO) | 3000 | http://localhost:3000 |
| Front Office (FO) | 3001 | http://localhost:3001 |
| PostgreSQL | 5432 | localhost:5432 |
| Mobile (Web) | Auto | Assigned by Flutter |

## Common Development Tasks

### First-time Setup

```bash
# 1. Start database
docker-compose -f docker-compose.dev.yml up -d

# 2. Install backend dependencies (automatic with dotnet run)
cd backend/PCF.API

# 3. Apply database migrations
dotnet ef database update

# 4. Install frontend dependencies
cd ../../frontend
pnpm install

# 5. Install mobile dependencies
cd ../mobile/pcf_mobile
flutter pub get
```

### Hot Reload Development

All platforms support hot reload:

- **Backend (.NET)**: Use `dotnet watch run` for automatic reload
- **Frontend (Next.js)**: Hot reload enabled by default with `pnpm dev`
- **Mobile (Flutter)**: Press `r` in terminal for hot reload, `R` for hot restart

### Code Quality Checks

```bash
# Backend - Run from backend/PCF.API/
dotnet build  # Compile and check for errors

# Frontend - Run from frontend/
pnpm type-check  # TypeScript type checking
pnpm lint        # ESLint
pnpm format      # Prettier formatting

# Mobile - Run from mobile/pcf_mobile/
flutter analyze  # Static analysis
flutter test     # Run tests
```

## Troubleshooting

### Backend Issues

**Port already in use:**
```bash
# Find process using port 5101
lsof -i :5101

# Kill the process
kill -9 <PID>
```

**Database connection issues:**
- Verify PostgreSQL is running: `docker-compose -f docker-compose.dev.yml ps`
- Check connection string in `appsettings.Development.json`
- Ensure database exists: `dotnet ef database update`

### Frontend Issues

**Module not found:**
```bash
# Clean and reinstall dependencies
rm -rf node_modules
pnpm install
```

**Port conflict:**
- Back Office default: port 3000
- Front Office default: port 3001
- Change port in `package.json` scripts if needed

### Mobile Issues

**CORS errors in Chrome:**
- Ensure using `--web-browser-flag --disable-web-security` flag
- Use VS Code launch configuration instead of command line

**Dependencies not found:**
```bash
# Clean and reinstall
flutter clean
flutter pub get
```

## Additional Resources

- [DEBUGGING_GUIDE.md](DEBUGGING_GUIDE.md) - Comprehensive debugging guide
- [DATABASE.md](DATABASE.md) - Database setup and configuration
- [STRUCTURE.md](STRUCTURE.md) - Project structure details
- [TECHNICAL.md](TECHNICAL.md) - Technical implementation details
