import { createBrowserRouter, Navigate } from 'react-router-dom';
import { ProtectedRoute } from './ProtectedRoute';
import { PublicOnlyRoute } from './PublicOnlyRoute';
import { AuthGuard } from './AuthGuard';
import { RouteError } from './RouteError';
import { RouteFallback } from './RouteFallback';
import { LandingPage } from '@/features/landing/LandingPage';
import { LoginPage } from '@/features/auth/LoginPage';
import { RegisterPage } from '@/features/auth/RegisterPage';

// Authenticated pages are code-split and loaded on first navigation
export const router = createBrowserRouter([
  {
    // Root: loading screen for lazy chunks on first load, error screen for any route failure
    HydrateFallback: RouteFallback,
    errorElement: <RouteError />,
    children: [
      // Public-only — guests only; authenticated users are sent to /dashboard
      {
        element: <PublicOnlyRoute />,
        children: [
          { path: '/', element: <LandingPage /> },
          { path: '/login', element: <LoginPage /> },
          { path: '/register', element: <RegisterPage /> },
        ],
      },

      // Onboarding — requires auth, full-page (no sidebar/navbar shell)
      {
        element: <AuthGuard />,
        children: [
          { path: '/onboarding/setup', lazy: () => import('@/features/onboarding/SetupWizard').then((m) => ({ Component: m.SetupWizard })) },
        ],
      },

      // App — requires auth + app layout (sidebar + navbar)
      {
        element: <ProtectedRoute />,
        children: [
          { path: '/dashboard', lazy: () => import('@/features/dashboard/DashboardPage').then((m) => ({ Component: m.DashboardPage })) },
          { path: '/planner', lazy: () => import('@/features/planner/PlannerPage').then((m) => ({ Component: m.PlannerPage })) },
          { path: '/history', lazy: () => import('@/features/history/HistoryPage').then((m) => ({ Component: m.HistoryPage })) },
          { path: '/progress', lazy: () => import('@/features/progress/ProgressPage').then((m) => ({ Component: m.ProgressPage })) },
          { path: '/profile', lazy: () => import('@/features/profile/ProfilePage').then((m) => ({ Component: m.ProfilePage })) },
        ],
      },

      // Fallback
      { path: '*', element: <Navigate to="/" replace /> },
    ],
  },
]);
