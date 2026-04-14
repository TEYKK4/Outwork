// Must match backend Domain/Enums exactly
export type FitnessGoal = 'WeightLoss' | 'MuscleGain' | 'Toning' | 'Endurance';

export type FitnessLevel = 'Beginner' | 'Intermediate' | 'Advanced';

// Must match backend Equipment [Flags] enum names
export type EquipmentType =
  | 'None'
  | 'Dumbbells'
  | 'Barbell'
  | 'PullUpBar'
  | 'Bench'
  | 'Machines'
  | 'ResistanceBands'
  | 'FullGym';

// Frontend display model (mapped from ProfileResponse)
export interface UserProfile {
  userId: string;
  firstName: string;
  lastName: string;
  heightCm: number;
  weightKg: number;
  age: number;
  gender: string;
  bmi: number;
  level: FitnessLevel;
  goal: FitnessGoal;
  availableEquipment: EquipmentType[];  // decoded from bitmask on receive
  workoutsPerWeek: number;
  healthIssues: string;
  notes: string;
  updatedAt: string;
  isComplete: boolean;
}

// Must match backend ProfileRequest DTO field names exactly
export interface ProfileUpdateRequest {
  firstName: string;
  lastName: string;
  heightCm: number;
  weightKg: number;
  age: number;
  gender: string;
  level: FitnessLevel;
  goal: FitnessGoal;
  availableEquipment: number;  // [Flags] bitmask integer
  workoutsPerWeek: number;
  healthIssues: string;
  notes: string;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}
