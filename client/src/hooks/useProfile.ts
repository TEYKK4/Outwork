import { useQuery } from '@tanstack/react-query';
import { getProfile } from '@/api/profile';
import { useProfileStore } from '@/store/profileStore';
import { useEffect } from 'react';

export function useProfile() {
  const { profile, setProfile } = useProfileStore();

  const query = useQuery({
    queryKey: ['profile'],
    queryFn: getProfile,
    staleTime: 5 * 60 * 1000,
  });

  useEffect(() => {
    if (query.data) {
      setProfile(query.data);
    }
  }, [query.data, setProfile]);

  return {
    profile: query.data ?? profile,
    isLoading: query.isLoading,
    error: query.error,
    refetch: query.refetch,
  };
}
