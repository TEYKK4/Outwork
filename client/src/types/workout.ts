export type FeedbackRating = 'TooEasy' | 'JustRight' | 'TooHard';

export interface WorkoutSummary {
  id: string;
  generatedAt: string;
  planName: string;
  dayCount: number;
  feedback: FeedbackRating | null;
}

export interface WorkoutHistoryResponse {
  items: WorkoutSummary[];
}
