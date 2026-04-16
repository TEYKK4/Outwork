import apiClient from './client';
import type { WorkoutSummary, WorkoutHistoryResponse, FeedbackRating } from '@/types/workout';
import type { WorkoutResponse } from '@/types/plan';

export interface GetHistoryParams {
  page?: number;
  pageSize?: number;
}

export async function getHistory(params: GetHistoryParams = {}): Promise<WorkoutHistoryResponse> {
  const res = await apiClient.get<WorkoutSummary[]>('/api/workout', { params });
  const items = res.data;
  return { items, totalCount: items.length };
}

export async function getSession(id: string): Promise<WorkoutResponse> {
  const res = await apiClient.get<WorkoutResponse>(`/api/workout/${id}`);
  return res.data;
}

export async function setFeedback(id: string, rating: FeedbackRating): Promise<void> {
  await apiClient.patch(`/api/workout/${id}/feedback`, { rating });
}

export async function deleteWorkout(id: string): Promise<void> {
  await apiClient.delete(`/api/workout/${id}`);
}

export async function getWeeklyStats(): Promise<{
  thisWeek: number;
  streak: number;
  weeklyWorkouts: { weekStart: string; count: number }[];
}> {
  const res = await apiClient.get('/api/workout/stats');
  return res.data;
}
