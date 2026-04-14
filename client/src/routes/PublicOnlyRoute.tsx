import { Navigate, Outlet } from 'react-router-dom';
import { useAuthStore } from '@/store/authStore';

/** Renders children only when the user is NOT authenticated.
 *  Authenticated users are sent straight to /dashboard. */
export function PublicOnlyRoute() {
  const { token } = useAuthStore();
  return token ? <Navigate to="/dashboard" replace /> : <Outlet />;
}
