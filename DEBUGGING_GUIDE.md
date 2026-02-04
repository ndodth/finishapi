# VS Code Debugging Guide - ProcureFresh

Complete guide for debugging all components of the ProcureFresh application.

---

## 📋 Quick Reference

### Available Debug Configurations

#### Backend (.NET API)
- **`.NET: Launch Backend API (Debug)`** - Launch API with debugger
- **`.NET: Attach to Backend API`** - Attach to running process
- **`.NET: Launch Backend with Watch`** - Auto-reload on changes

#### Frontend (Next.js)
**Back Office (BO) - Port 3000:**
- **`Next.js BO: Server (Debug)`** - Debug server-side (API routes, Server Components)
- **`Next.js BO: Client (Chrome)`** - Debug client-side (React components)
- **`Next.js BO: Attach to Chrome`** - Attach to existing Chrome instance

**Front Office (FO) - Port 3001:**
- **`Next.js FO: Server (Debug)`** - Debug server-side (API routes, Server Components)
- **`Next.js FO: Client (Chrome)`** - Debug client-side (React components)
- **`Next.js FO: Attach to Chrome`** - Attach to existing Chrome instance

#### Mobile (Flutter)
- **`PCF Mobile - Chrome (Debug)`** - Web debugging with auto-start backend
- **`PCF Mobile - Desktop (macOS)`** - macOS app debugging
- **`PCF Mobile - Mobile Device`** - Physical device debugging

#### Full Stack Combinations
- **`Full Stack: Backend + BO Frontend`** - Backend + Back Office
- **`Full Stack: Backend + FO Frontend`** - Backend + Front Office
- **`Full Stack: Backend + Both Frontends`** - Backend + BO + FO
- **`Full Stack: Backend + Mobile (Chrome)`** - Backend + Mobile Web
- **`Full Stack: All (Backend + BO + FO + Mobile)`** - Everything at once

---

## 🚀 Getting Started

### 1. Backend Debugging (.NET API)

**Simple Launch:**
```
F5 or Run → .NET: Launch Backend API (Debug)
```

**Features:**
- ✅ Breakpoints in C# code
- ✅ Watch variables
- ✅ Step through code
- ✅ Inspect HTTP requests/responses
- ✅ Database query inspection

**Ports:**
- API: `http://localhost:5101`
- Health Check: `http://localhost:5101/healthstatus`

---

### 2. Frontend Debugging (Next.js)

#### Option A: Server-Side Debugging (API Routes, Server Components)

**For Back Office:**
```
F5 → Next.js BO: Server (Debug)
```

**For Front Office:**
```
F5 → Next.js FO: Server (Debug)
```

**What you can debug:**
- ✅ API route handlers (`app/api/**/route.ts`)
- ✅ Server Components
- ✅ Data fetching (Server-side)
- ✅ Server Actions
- ✅ Middleware

**Ports:**
- BO: `http://localhost:3000`
- FO: `http://localhost:3001`

#### Option B: Client-Side Debugging (React Components)

**For Back Office:**
```
1. Start BO server: Terminal → pnpm dev (in frontend/apps/bo)
2. F5 → Next.js BO: Client (Chrome)
```

**For Front Office:**
```
1. Start FO server: Terminal → pnpm dev (in frontend/apps/fo)
2. F5 → Next.js FO: Client (Chrome)
```

**What you can debug:**
- ✅ React components
- ✅ Hooks (useState, useEffect, etc.)
- ✅ Event handlers
- ✅ Client-side data fetching
- ✅ Browser APIs

#### Option C: Full Next.js Debugging (Both Server & Client)

**For complete coverage:**
```
1. F5 → Next.js BO: Server (Debug) or Next.js FO: Server (Debug)
   (This launches both server and opens Chrome automatically)
2. Set breakpoints in both server and client code
3. Debug seamlessly across the stack
```

---

### 3. Full Stack Debugging

#### Backend + Single Frontend

**Back Office:**
```
F5 → Full Stack: Backend + BO Frontend
```

**Front Office:**
```
F5 → Full Stack: Backend + FO Frontend
```

**What happens:**
1. Builds backend
2. Launches .NET API on port 5101
3. Launches Next.js server (BO on 3000 or FO on 3001)
4. Opens Chrome with debugger attached
5. You can debug both .NET and Next.js simultaneously

#### Backend + Both Frontends

```
F5 → Full Stack: Backend + Both Frontends
```

**Runs:**
- .NET API on port 5101
- BO on port 3000
- FO on port 3001

**Perfect for:**
- Testing interactions between BO and FO
- Testing shared backend APIs
- Multi-tenant scenarios

#### Everything (Backend + BO + FO + Mobile)

```
F5 → Full Stack: All (Backend + BO + FO + Mobile)
```

**Runs:**
- .NET API on port 5101
- BO on port 3000
- FO on port 3001
- Mobile on Chrome

**Use case:**
- Full system integration testing
- End-to-end debugging
- Cross-platform testing

---

## 🎯 Common Debugging Scenarios

### Scenario 1: Debug Login Flow (Backend + Frontend)

**Goal:** Debug from frontend form submission to backend authentication

**Steps:**
1. Launch: `Full Stack: Backend + FO Frontend`
2. Set breakpoint in `frontend/apps/fo/src/app/login/page.tsx` (login form submit)
3. Set breakpoint in `backend/PCF.Application/Auth/Handlers/LoginCommandHandler.cs`
4. Open browser: `http://localhost:3001/login`
5. Fill form and submit
6. Debugger stops at frontend → step through → hits backend → step through
7. Inspect JWT token creation, database queries, password hashing

### Scenario 2: Debug API Route

**Goal:** Debug Next.js API route

**Steps:**
1. Launch: `Next.js FO: Server (Debug)`
2. Set breakpoint in `frontend/apps/fo/src/app/api/*/route.ts`
3. Make API call from frontend or Postman
4. Debugger stops → inspect request/response

### Scenario 3: Debug React Component State

**Goal:** Debug why component state isn't updating

**Steps:**
1. Start FO: `pnpm dev` in `frontend/apps/fo`
2. Launch: `Next.js FO: Client (Chrome)`
3. Set breakpoint in component file
4. Interact with component → debugger stops
5. Inspect `useState`, `useEffect`, props, context

### Scenario 4: Debug Database Query

**Goal:** See what SQL is being generated

**Steps:**
1. Launch: `.NET: Launch Backend API (Debug)`
2. Set breakpoint in repository or handler
3. Make API call
4. Step through → watch EF Core generate SQL
5. Check Debug Console for SQL logs (if `EnableSensitiveDataLogging` is on)

### Scenario 5: Debug Mobile + Backend

**Goal:** Debug Flutter app calling backend API

**Steps:**
1. Launch: `Full Stack: Backend + Mobile (Chrome)`
2. Set breakpoint in Flutter code (`mobile/pcf_mobile/lib/`)
3. Set breakpoint in backend handler
4. Use mobile app → debugger hits Flutter → hits backend
5. Inspect API calls, responses, state management

---

## ⚙️ VS Code Tasks

Run these from Command Palette (`Cmd+Shift+P` → `Tasks: Run Task`)

### Backend Tasks
- **`build-backend`** - Build .NET solution
- **`watch-backend`** - Auto-reload on changes
- **`clean-backend`** - Clean build artifacts
- **`restore-backend`** - Restore NuGet packages
- **`Start Backend API`** - Run backend in background
- **`Stop Backend API`** - Stop backend processes

### Frontend Tasks
- **`Start Frontend BO (Back Office)`** - Run BO dev server
- **`Start Frontend FO (Front Office)`** - Run FO dev server
- **`Stop Frontend Servers`** - Stop all Next.js servers
- **`Install Frontend Dependencies`** - Run `pnpm install`

### Mobile Tasks
- **`Flutter: Analyze`** - Code analysis
- **`Flutter: Test`** - Run tests
- **`Flutter: Clean & Get`** - Clean + get dependencies

---

## 🔧 Configuration Files

### `.vscode/launch.json`
All debug configurations (16 configs + 6 compounds)

### `.vscode/tasks.json`
All build and run tasks (17 tasks)

### `.vscode/settings.json`
Workspace settings for debugging

---

## 💡 Pro Tips

### 1. Logpoints (No Breakpoint Pause)
- Right-click line number → Add Logpoint
- Enter message: `User: {user.Username}`
- Logs to Debug Console without stopping

### 2. Conditional Breakpoints
- Right-click breakpoint → Edit Breakpoint → Condition
- Example: `userId == "USR-2025100001"`
- Only breaks when condition is true

### 3. Debug Console
- Execute code during debugging
- Try: `user.Username` or `await _context.Users.CountAsync()`
- Works in .NET and Next.js (Node) debugging

### 4. Watch Expressions
- Add variables to Watch panel
- Persists across debug sessions
- Updates automatically on each step

### 5. Multiple Debug Sessions
- Debug backend + frontend simultaneously
- Each has its own Debug Console
- Switch between sessions in Call Stack panel

### 6. Source Maps
- Next.js automatically generates source maps
- Breakpoints work in TypeScript source (not compiled JS)
- If breakpoints don't work, restart with `Cmd+Shift+F5`

### 7. Hot Reload
- Next.js: Changes auto-reload (keep debugger attached)
- .NET: Use "Launch with Watch" for auto-reload
- Flutter: Hot reload with `r` in terminal

---

## 🐛 Troubleshooting

### Frontend breakpoints not working
**Problem:** Breakpoints show as grey circles
**Solution:**
1. Ensure source maps are enabled (default in Next.js dev mode)
2. Restart debugger: `Cmd+Shift+F5`
3. Check `sourceMapPathOverrides` in launch.json
4. Clear Next.js cache: `rm -rf .next`

### Backend breakpoints not binding
**Problem:** "Breakpoint will not be hit"
**Solution:**
1. Rebuild solution: `Cmd+Shift+B`
2. Check you're in Debug mode (not Release)
3. Ensure symbols (.pdb) are being generated
4. Clean + rebuild: `dotnet clean && dotnet build`

### Port already in use
**Problem:** "EADDRINUSE: address already in use :::3000"
**Solution:**
```bash
# Kill process on port 3000
lsof -ti:3000 | xargs kill -9

# Or use task: Stop Frontend Servers
```

### Multiple debug sessions conflict
**Problem:** Debugger attaches to wrong process
**Solution:**
1. Stop all debug sessions: "Stop All" button (Shift+F5)
2. Use compound configurations (they manage order)
3. Wait 2 seconds between launching multiple debuggers

### Chrome debugger can't connect
**Problem:** "Cannot connect to runtime process"
**Solution:**
1. Close all Chrome instances
2. Ensure Chrome is default browser (or specify path in launch.json)
3. Try "Attach to Chrome" instead of "Launch"
4. Check if another debugger is attached

---

## 📚 Resources

### Official Documentation
- [VS Code Debugging](https://code.visualstudio.com/docs/editor/debugging)
- [Next.js Debugging](https://nextjs.org/docs/app/building-your-application/configuring/debugging)
- [.NET Debugging](https://code.visualstudio.com/docs/languages/dotnet)
- [Flutter Debugging](https://docs.flutter.dev/testing/debugging)

### Project Documentation
- [CLAUDE.md](CLAUDE.md) - Project structure and guidelines
- [AUTH_IMPLEMENTATION_STATUS.md](AUTH_IMPLEMENTATION_STATUS.md) - Auth system status

---

## 🎓 Learning Path

**Beginner:**
1. Start with single component debugging (backend OR frontend)
2. Use simple breakpoints and stepping
3. Practice with `console.log` / `Debug.WriteLine`

**Intermediate:**
4. Try Full Stack configurations
5. Use conditional breakpoints and watch expressions
6. Debug API calls across layers

**Advanced:**
7. Debug all layers simultaneously
8. Use logpoints and performance profiling
9. Create custom debug configurations

---

**Last Updated:** 2025-10-16
**Maintained By:** ProcureFresh Development Team
