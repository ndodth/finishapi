# Authentication Setup - Front Office

## 📱 Mobile-First Design

This authentication system is built with a mobile-first approach, ensuring optimal user experience across all devices.

## ✨ Features

### Pages Created
- **Login Page** (`/login`) - Clean, mobile-optimized login form
- **Register Page** (`/register`) - Comprehensive registration with password strength indicator
- **Home Page** (`/`) - Protected dashboard showing user profile

### Components
- **LogoutButton** - Reusable logout button component
- **UserProfile** - Dashboard component showing user information

### Services
- **authService** - Complete authentication API client
  - Login
  - Register
  - Logout
  - Token refresh
  - Token storage (localStorage)

## 🎨 Design Features

### Mobile-First Responsive Design
- Fluid layouts that adapt to any screen size
- Touch-friendly buttons and inputs
- Optimized spacing for mobile devices
- Two-column layout on desktop for better space utilization

### UI Components
- Gradient backgrounds (green theme)
- Rounded card designs
- Icon-enhanced input fields
- Password visibility toggle
- Password strength indicator
- Loading states with spinners
- Error message displays
- Success/status badges

### Accessibility
- Proper form labels
- Keyboard navigation support
- Focus states on interactive elements
- Screen reader friendly

## 🚀 Getting Started

### 1. Install Dependencies

```bash
cd /Users/notactics/Project/pcf/frontend/apps/fo
pnpm install
```

### 2. Configure Environment

Create `.env.local` file (already created):

```env
NEXT_PUBLIC_API_URL=http://localhost:5101
```

### 3. Start Backend API

Make sure your .NET backend is running on port 5101:

```bash
cd /Users/notactics/Project/pcf/backend/PCF.API
dotnet run dev
```

### 4. Start Frontend Development Server

```bash
pnpm dev
```

The app will be available at http://localhost:3001

## 📄 Pages

### Login Page
- **URL**: `/login`
- **Features**:
  - Username or email input (sent as `loginKey` to backend)
  - Password input with show/hide toggle
  - Remember me checkbox
  - Forgot password link
  - Sign up link
  - Error message display
  - Loading state during authentication

### Register Page
- **URL**: `/register`
- **Features**:
  - First name and last name (optional)
  - Username (required)
  - Email (required)
  - Phone number (optional)
  - Password with strength indicator (required)
  - Confirm password (required)
  - Terms of service agreement
  - Password validation (minimum 8 characters)
  - Real-time password strength feedback
  - Two-column layout on desktop

### Home/Dashboard Page
- **URL**: `/`
- **Protected**: Requires authentication
- **Features**:
  - Welcome message with user's name
  - Profile information card
  - Account status indicators
  - Roles display
  - Permissions display
  - Logout button

## 🔐 Authentication Flow

### 1. Registration
1. User fills registration form
2. Client validates password match and strength
3. Sends request to `/api/auth/register`
4. On success, stores tokens and redirects to home
5. User is automatically logged in

### 2. Login
1. User enters credentials (username or email + password)
2. Client sends request to `/api/auth/login` with `loginKey` field
3. Backend validates credentials (loginKey can be username or email)
4. Returns access token, refresh token, and user data
5. Client stores tokens in localStorage
6. Redirects to home page

### 3. Protected Pages
1. UserProfile component checks authentication on mount
2. If not authenticated, redirects to `/login`
3. If authenticated, displays user information
4. Auto-loads user data from localStorage

### 4. Logout
1. User clicks logout button
2. Client sends logout request to backend
3. Client clears tokens from localStorage
4. Redirects to `/login`

## 📱 Mobile Optimization

### Responsive Breakpoints
- **Mobile**: < 640px (sm)
- **Tablet**: 640px - 768px (md)
- **Desktop**: > 768px (lg)

### Mobile Features
- Full-width forms on small screens
- Grid layout adapts to single column
- Larger touch targets (44px minimum)
- Optimized font sizes
- Reduced padding on mobile
- Stacked navigation elements

### Touch Enhancements
- Larger button sizes (py-3)
- Adequate spacing between elements
- No hover-only interactions
- Touch-friendly toggles

## 🎨 Design System

### Colors
- **Primary**: Green (Tailwind green-600)
- **Success**: Green shades
- **Error**: Red shades
- **Info**: Blue shades
- **Warning**: Yellow shades

### Typography
- **Headings**: Bold, larger sizes
- **Body**: Regular weight, comfortable reading size
- **Small text**: Used for labels and hints

### Spacing
- Consistent padding and margins
- Adequate white space
- Clear visual hierarchy

## 🔧 Configuration

### API Endpoints
All endpoints are prefixed with `NEXT_PUBLIC_API_URL/api/auth`:

- `POST /register` - User registration
- `POST /login` - User login
- `POST /logout` - User logout
- `POST /refresh` - Refresh access token

### Token Storage
Tokens are stored in localStorage:
- `access_token` - JWT access token
- `refresh_token` - JWT refresh token
- `user` - User data (JSON string)

## 🐛 Troubleshooting

### CORS Issues
If you encounter CORS errors, make sure your backend API allows requests from `http://localhost:3001`.

### API Connection Issues
1. Verify backend is running on port 5101
2. Check `.env.local` has correct API URL
3. Ensure network connectivity

### Styling Not Loading
1. Make sure Tailwind CSS dependencies are installed
2. Restart dev server after installing dependencies
3. Clear Next.js cache: `rm -rf .next`

## 📝 Next Steps

1. **Email Verification**: Implement email verification flow
2. **Password Reset**: Add forgot password functionality
3. **Social Login**: Add OAuth providers (Google, Facebook, etc.)
4. **Two-Factor Authentication**: Implement 2FA for enhanced security
5. **Session Management**: Show active sessions and allow revoking
6. **Profile Editing**: Allow users to update their profile information

## 🌐 Browser Support

- Chrome/Edge (latest)
- Firefox (latest)
- Safari (latest)
- Mobile Safari (iOS 12+)
- Chrome Mobile (Android 8+)

## 📚 Technologies Used

- **Next.js 15** - React framework
- **React 19** - UI library
- **TypeScript 5** - Type safety
- **Tailwind CSS 3** - Utility-first CSS
- **Next.js App Router** - Modern routing
- **localStorage** - Client-side storage

---

**Built with ❤️ for ProcureFresh**
