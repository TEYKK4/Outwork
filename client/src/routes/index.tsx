import { createBrowserRouter, Navigate } from 'react-router-dom';
import { ProtectedRoute } from './ProtectedRoute';
import { PublicOnlyRoute } from './PublicOnlyRoute';
import { AuthGuard } from './AuthGuard';
import { LandingPage } from '@/features/landing/LandingPage';
import { LoginPage } from '@/features/auth/LoginPage';
import { RegisterPage } from '@/features/auth/RegisterPage';
import { SetupWizard } from '@/features/onboarding/SetupWizard';
import { DashboardPage } from '@/features/dashboard/DashboardPage';
import { PlannerPage } from '@/features/planner/PlannerPage';
import { HistoryPage } from '@/features/history/HistoryPage';
import { ProgressPage } from '@/features/progress/ProgressPage';
import { ProfilePage } from '@/features/profile/ProfilePage';

export const router = createBrowserRouter([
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
      { path: '/onboarding/setup', element: <SetupWizard /> },
    ],
  },

  // App — requires auth + app layout (sidebar + navbar)
  {
    element: <ProtectedRoute />,
    children: [
      { path: '/dashboard', element: <DashboardPage /> },
      { path: '/planner', element: <PlannerPage /> },
      { path: '/history', element: <HistoryPage /> },
      { path: '/progress', element: <ProgressPage /> },
      { path: '/profile', element: <ProfilePage /> },
    ],
  },

  // Fallback
  { path: '*', element: <Navigate to="/" replace /> },
]);
