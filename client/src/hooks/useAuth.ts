import { useAuthStore } from '@/store/authStore';

export function useAuth() {
  const { token, login, logout, isAuthenticated } = useAuthStore();
  return { token, login, logout, isAuthenticated };
}
