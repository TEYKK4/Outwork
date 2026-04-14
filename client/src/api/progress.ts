import apiClient from './client';
import type { WeightEntry, AddWeightEntryRequest, ProgressStats } from '@/types/progress';

export async function getWeightLog(): Promise<WeightEntry[]> {
  const res = await apiClient.get<WeightEntry[]>('/api/progress/weight');
  return res.data;
}

export async function addWeightEntry(data: AddWeightEntryRequest): Promise<WeightEntry> {
  const res = await apiClient.post<WeightEntry>('/api/progress/weight', data);
  return res.data;
}

export async function getProgressStats(): Promise<ProgressStats> {
  const res = await apiClient.get<ProgressStats>('/api/progress/stats');
  return res.data;
}
