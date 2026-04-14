import apiClient from './client';
import type { UserProfile, ProfileUpdateRequest, ChangePasswordRequest } from '@/types/profile';
import { bitmaskToEquipment } from '@/lib/constants';
import type { EquipmentType } from '@/types/profile';

// Backend returns equipment as an integer bitmask; decode it for the frontend
function mapResponse(data: Omit<UserProfile, 'availableEquipment' | 'isComplete'> & {
  availableEquipment: number;
}): UserProfile {
  return {
    ...data,
    availableEquipment: bitmaskToEquipment(data.availableEquipment) as EquipmentType[],
    isComplete: data.heightCm > 0 && data.age > 0,
  };
}

export async function getProfile(): Promise<UserProfile> {
  const res = await apiClient.get<Parameters<typeof mapResponse>[0]>('/api/profile');
  return mapResponse(res.data);
}

export async function updateProfile(data: ProfileUpdateRequest): Promise<UserProfile> {
  const res = await apiClient.put<Parameters<typeof mapResponse>[0]>('/api/profile', data);
  return mapResponse(res.data);
}

export async function changePassword(data: ChangePasswordRequest): Promise<void> {
  await apiClient.post('/api/auth/change-password', data);
}
