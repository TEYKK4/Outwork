export interface Exercise {
  name: string;
  sets: number;
  reps: string;
  restSeconds: number;
  notes: string | null;
}

export interface WorkoutDay {
  dayNumber: number;
  focus: string;
  exercises: Exercise[];
}

export interface WorkoutPlan {
  planName: string;
  days: WorkoutDay[];
}

// Backend WorkoutResponse shape
export interface WorkoutResponse {
  id: string;
  generatedAt: string;
  plan: WorkoutPlan;
  feedback: number | null;
}
