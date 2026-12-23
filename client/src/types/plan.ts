import type { FitnessGoal, FitnessLevel, EquipmentType } from './profile';
import type { FeedbackRating } from './workout';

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
  feedback: FeedbackRating | null;
}

export interface WizardData {
  goal: FitnessGoal;
  level: FitnessLevel;
  workoutsPerWeek: number;
  equipmentOverride: EquipmentType[];
  sessionNotes: string;
}
