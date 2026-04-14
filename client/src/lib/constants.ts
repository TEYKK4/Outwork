// Values must match backend FitnessGoal enum exactly
export const FITNESS_GOALS = [
  { value: 'WeightLoss', label: 'Weight Loss' },
  { value: 'MuscleGain', label: 'Muscle Gain' },
  { value: 'Toning', label: 'Toning' },
  { value: 'Endurance', label: 'Endurance' },
] as const;

export const FITNESS_LEVELS = [
  { value: 'Beginner', label: 'Beginner' },
  { value: 'Intermediate', label: 'Intermediate' },
  { value: 'Advanced', label: 'Advanced' },
] as const;

// Values must match backend Equipment [Flags] enum names
// Bitmask: None=0, Dumbbells=1, Barbell=2, PullUpBar=4, Bench=8, Machines=16, ResistanceBands=32
export const EQUIPMENT_OPTIONS = [
  { value: 'None', label: 'No Equipment', bit: 0 },
  { value: 'Dumbbells', label: 'Dumbbells', bit: 1 },
  { value: 'Barbell', label: 'Barbell', bit: 2 },
  { value: 'PullUpBar', label: 'Pull-up Bar', bit: 4 },
  { value: 'Bench', label: 'Bench', bit: 8 },
  { value: 'Machines', label: 'Machines', bit: 16 },
  { value: 'ResistanceBands', label: 'Resistance Bands', bit: 32 },
  { value: 'FullGym', label: 'Full Gym', bit: 31 },
] as const;

export const GENDER_OPTIONS = [
  { value: 'Male', label: 'Male' },
  { value: 'Female', label: 'Female' },
  { value: 'Other', label: 'Other' },
] as const;

/** Convert string[] of equipment names → [Flags] bitmask integer */
export function equipmentToBitmask(selected: string[]): number {
  return EQUIPMENT_OPTIONS.filter((e) => selected.includes(e.value))
    .reduce((acc, e) => acc | e.bit, 0);
}

/** Convert [Flags] bitmask integer → string[] of equipment names */
export function bitmaskToEquipment(mask: number): string[] {
  if (mask === 0) return ['None'];
  return EQUIPMENT_OPTIONS.filter((e) => e.bit !== 0 && e.bit !== 31 && (mask & e.bit) === e.bit)
    .map((e) => e.value);
}

export const NAV_ITEMS = [
  { path: '/dashboard', label: 'Dashboard', icon: 'LayoutDashboard' },
  { path: '/planner', label: 'AI Planner', icon: 'Sparkles' },
  { path: '/history', label: 'History', icon: 'History' },
  { path: '/progress', label: 'Progress', icon: 'TrendingUp' },
  { path: '/profile', label: 'Profile', icon: 'User' },
] as const;
