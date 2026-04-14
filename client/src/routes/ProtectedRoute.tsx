import { Navigate, Outlet } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { useEffect } from 'react';
import { useAuthStore } from '@/store/authStore';
import { useProfileStore } from '@/store/profileStore';
import { getProfile } from '@/api/profile';
import { Sidebar } from '@/components/shared/Sidebar';
import { Navbar } from '@/components/shared/Navbar';

export function ProtectedRoute() {
  const { token } = useAuthStore();
  const { profile, setProfile } = useProfileStore();

  const { data, isLoading } = useQuery({
    queryKey: ['profile'],
    queryFn: getProfile,
    enabled: !!token,
    retry: false,
    staleTime: 5 * 60 * 1000,
  });

  useEffect(() => {
    if (data) setProfile(data);
  }, [data, setProfile]);

  if (!token) return <Navigate to="/login" replace />;

  // Still loading and no cached profile in store yet — wait silently
  if (isLoading && !profile) return null;

  // Fetch complete, no profile exists → needs onboarding
  if (!isLoading && !data && !profile) return <Navigate to="/onboarding/setup" replace />;

  return (
    <div className="flex min-h-screen bg-background">
      <Sidebar />
      <div className="flex flex-1 flex-col min-w-0">
        <Navbar />
        <main className="flex-1">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
