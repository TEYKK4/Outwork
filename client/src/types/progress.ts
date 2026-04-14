export interface WeightEntry {
  id: string;
  weightKg: number;
  recordedOn: string;  // DateOnly serialized as "yyyy-MM-dd"
  notes: string;
  createdAt: string;
}

export interface AddWeightEntryRequest {
  weightKg: number;
  recordedOn: string;
  notes?: string;
}

export interface WeeklyWorkouts {
  weekStart: string;
  count: number;
}

export interface ProgressStats {
  startingWeight: number | null;
  currentWeight: number | null;
  totalChange: number | null;
  weeklyWorkouts: WeeklyWorkouts[];
}
