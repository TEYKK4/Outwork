import apiClient from './client';
import type { WorkoutResponse } from '@/types/plan';

export async function generateWorkout(message?: string, basePlanId?: string): Promise<WorkoutResponse> {
  const res = await apiClient.post<WorkoutResponse>('/api/workout/generate', { message, basePlanId });
  return res.data;
}
