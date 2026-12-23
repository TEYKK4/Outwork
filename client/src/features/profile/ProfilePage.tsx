import { useEffect } from 'react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { z } from 'zod';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { PageWrapper } from '@/components/shared/PageWrapper';
import { LoadingSkeleton } from '@/components/shared/LoadingSkeleton';
import { ErrorAlert } from '@/components/shared/ErrorAlert';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Slider } from '@/components/ui/slider';
import {
  Form,
  FormControl,
  FormField,
  FormItem,
  FormLabel,
  FormMessage,
} from '@/components/ui/form';
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/ui/select';
import { Checkbox } from '@/components/ui/checkbox';
import axios from 'axios';
import { useProfile } from '@/hooks/useProfile';
import { updateProfile, changePassword } from '@/api/profile';
import { useProfileStore } from '@/store/profileStore';
import {
  FITNESS_GOALS,
  FITNESS_LEVELS,
  EQUIPMENT_OPTIONS,
  GENDER_OPTIONS,
  equipmentToBitmask,
} from '@/lib/constants';
import type { FitnessGoal, FitnessLevel } from '@/types/profile';
import { toast } from 'sonner';

/* ── Body Metrics schema ── */
const metricsSchema = z.object({
  firstName: z.string().min(1, 'Required'),
  lastName: z.string().min(1, 'Required'),
  heightCm: z.number().min(100, 'Min 100 cm').max(250, 'Max 250 cm'),
  weightKg: z.number().min(30, 'Min 30 kg').max(300, 'Max 300 kg'),
  age: z.number().min(14, 'Must be at least 14').max(80, 'Max 80'),
  gender: z.string().min(1, 'Required'),
});
type MetricsValues = z.infer<typeof metricsSchema>;

/* ── Fitness Goals schema ── */
const goalsSchema = z.object({
  goal: z.string().min(1, 'Required'),
  level: z.string().min(1, 'Required'),
  workoutsPerWeek: z.number().min(1).max(7),
  equipmentNames: z.array(z.string()).min(1, 'Select at least one'),
  healthIssues: z.string(),
  notes: z.string(),
});
type GoalsValues = z.infer<typeof goalsSchema>;

/* ── Password schema ── */
const passwordSchema = z
  .object({
    currentPassword: z.string().min(1, 'Required'),
    newPassword: z.string().min(8, 'Minimum 8 characters'),
    confirmPassword: z.string(),
  })
  .refine((d) => d.newPassword === d.confirmPassword, {
    message: 'Passwords do not match',
    path: ['confirmPassword'],
  });
type PasswordValues = z.infer<typeof passwordSchema>;

export function ProfilePage() {
  const { profile, isLoading, error } = useProfile();
  const { setProfile } = useProfileStore();
  const queryClient = useQueryClient();

  const metricsForm = useForm<MetricsValues>({
    resolver: zodResolver(metricsSchema),
    defaultValues: { firstName: '', lastName: '', heightCm: 175, weightKg: 70, age: 25, gender: '' },
  });

  const goalsForm = useForm<GoalsValues>({
    resolver: zodResolver(goalsSchema),
    defaultValues: {
      goal: 'WeightLoss',
      level: 'Beginner',
      workoutsPerWeek: 3,
      equipmentNames: ['None'],
      healthIssues: '',
      notes: '',
    },
  });

  const passwordForm = useForm<PasswordValues>({
    resolver: zodResolver(passwordSchema),
    defaultValues: { currentPassword: '', newPassword: '', confirmPassword: '' },
  });

  useEffect(() => {
    if (!profile) return;
    metricsForm.reset({
      firstName: profile.firstName,
      lastName: profile.lastName,
      heightCm: profile.heightCm,
      weightKg: profile.weightKg,
      age: profile.age,
      gender: profile.gender,
    });
    goalsForm.reset({
      goal: profile.goal,
      level: profile.level,
      workoutsPerWeek: profile.workoutsPerWeek || 3,
      equipmentNames: profile.availableEquipment,
      healthIssues: profile.healthIssues,
      notes: profile.notes,
    });
  }, [profile]); // eslint-disable-line react-hooks/exhaustive-deps

  const updateMutation = useMutation({
    mutationFn: updateProfile,
    onSuccess: (data) => {
      setProfile(data);
      queryClient.invalidateQueries({ queryKey: ['profile'] });
      toast.success('Profile updated.');
    },
    onError: () => toast.error('Failed to update profile.'),
  });

  const passwordMutation = useMutation({
    mutationFn: changePassword,
    onSuccess: () => {
      toast.success('Password changed.');
      passwordForm.reset();
    },
    onError: (err) => {
      const message = axios.isAxiosError(err) ? err.response?.data?.error : undefined;
      toast.error(message ?? 'Failed to change password.');
    },
  });

  function onSaveMetrics(values: MetricsValues) {
    if (!profile) return;
    updateMutation.mutate({
      ...values,
      goal: profile.goal,
      level: profile.level,
      availableEquipment: equipmentToBitmask(profile.availableEquipment),
      workoutsPerWeek: profile.workoutsPerWeek || 3,
      healthIssues: profile.healthIssues,
      notes: profile.notes,
    });
  }

  function onSaveGoals(values: GoalsValues) {
    if (!profile) return;
    updateMutation.mutate({
      firstName: profile.firstName,
      lastName: profile.lastName,
      heightCm: profile.heightCm,
      weightKg: profile.weightKg,
      age: profile.age,
      gender: profile.gender,
      goal: values.goal as FitnessGoal,
      level: values.level as FitnessLevel,
      availableEquipment: equipmentToBitmask(values.equipmentNames),
      workoutsPerWeek: values.workoutsPerWeek,
      healthIssues: values.healthIssues,
      notes: values.notes,
    });
  }

  function onChangePassword(values: PasswordValues) {
    passwordMutation.mutate({
      currentPassword: values.currentPassword,
      newPassword: values.newPassword,
    });
  }

  if (isLoading) return <LoadingSkeleton />;
  if (error) {
    return (
      <PageWrapper title="Profile">
        <ErrorAlert message="Failed to load profile." />
      </PageWrapper>
    );
  }

  return (
    <PageWrapper title="Profile">
      <Tabs defaultValue="metrics" className="space-y-6">
        <TabsList className="bg-card border border-border">
          <TabsTrigger value="metrics" className="data-[state=active]:bg-primary data-[state=active]:text-primary-foreground">
            Body Metrics
          </TabsTrigger>
          <TabsTrigger value="goals" className="data-[state=active]:bg-primary data-[state=active]:text-primary-foreground">
            Fitness Goals
          </TabsTrigger>
          <TabsTrigger value="security" className="data-[state=active]:bg-primary data-[state=active]:text-primary-foreground">
            Security
          </TabsTrigger>
        </TabsList>

        {/* ── Body Metrics ── */}
        <TabsContent value="metrics">
          <Card className="bg-card border-border">
            <CardHeader>
              <CardTitle className="text-base">Body Metrics</CardTitle>
            </CardHeader>
            <CardContent>
              <Form {...metricsForm}>
                <form onSubmit={metricsForm.handleSubmit(onSaveMetrics)} className="space-y-5">
                  <div className="grid grid-cols-2 gap-4">
                    <FormField
                      control={metricsForm.control}
                      name="firstName"
                      render={({ field }) => (
                        <FormItem>
                          <FormLabel>First Name</FormLabel>
                          <FormControl>
                            <Input className="bg-background border-border" {...field} />
                          </FormControl>
                          <FormMessage />
                        </FormItem>
                      )}
                    />
                    <FormField
                      control={metricsForm.control}
                      name="lastName"
                      render={({ field }) => (
                        <FormItem>
                          <FormLabel>Last Name</FormLabel>
                          <FormControl>
                            <Input className="bg-background border-border" {...field} />
                          </FormControl>
                          <FormMessage />
                        </FormItem>
                      )}
                    />
                  </div>
                  <div className="grid grid-cols-3 gap-4">
                    <FormField
                      control={metricsForm.control}
                      name="heightCm"
                      render={({ field }) => (
                        <FormItem>
                          <FormLabel>Height (cm)</FormLabel>
                          <FormControl>
                            <Input
                              type="number"
                              className="bg-background border-border"
                              value={field.value}
                              onChange={(e) => field.onChange(e.target.valueAsNumber)}
                            />
                          </FormControl>
                          <FormMessage />
                        </FormItem>
                      )}
                    />
                    <FormField
                      control={metricsForm.control}
                      name="weightKg"
                      render={({ field }) => (
                        <FormItem>
                          <FormLabel>Weight (kg)</FormLabel>
                          <FormControl>
                            <Input
                              type="number"
                              step="0.1"
                              className="bg-background border-border"
                              value={field.value}
                              onChange={(e) => field.onChange(e.target.valueAsNumber)}
                            />
                          </FormControl>
                          <FormMessage />
                        </FormItem>
                      )}
                    />
                    <FormField
                      control={metricsForm.control}
                      name="age"
                      render={({ field }) => (
                        <FormItem>
                          <FormLabel>Age</FormLabel>
                          <FormControl>
                            <Input
                              type="number"
                              className="bg-background border-border"
                              value={field.value}
                              onChange={(e) => field.onChange(e.target.valueAsNumber)}
                            />
                          </FormControl>
                          <FormMessage />
                        </FormItem>
                      )}
                    />
                  </div>
                  <FormField
                    control={metricsForm.control}
                    name="gender"
                    render={({ field }) => (
                      <FormItem>
                        <FormLabel>Gender</FormLabel>
                        <Select onValueChange={field.onChange} value={field.value}>
                          <FormControl>
                            <SelectTrigger className="bg-background border-border">
                              <SelectValue placeholder="Select gender" />
                            </SelectTrigger>
                          </FormControl>
                          <SelectContent className="bg-card border-border">
                            {GENDER_OPTIONS.map((g) => (
                              <SelectItem key={g.value} value={g.value}>{g.label}</SelectItem>
                            ))}
                          </SelectContent>
                        </Select>
                        <FormMessage />
                      </FormItem>
                    )}
                  />
                  {profile && (
                    <p className="text-xs text-muted-foreground">
                      BMI: <span className="text-foreground font-mono">{profile.bmi.toFixed(1)}</span>
                    </p>
                  )}
                  <Button
                    type="submit"
                    disabled={updateMutation.isPending}
                    className="bg-primary text-primary-foreground hover:bg-primary/90"
                  >
                    {updateMutation.isPending ? 'Saving…' : 'Save Changes'}
                  </Button>
                </form>
              </Form>
            </CardContent>
          </Card>
        </TabsContent>

        {/* ── Fitness Goals ── */}
        <TabsContent value="goals">
          <Card className="bg-card border-border">
            <CardHeader>
              <CardTitle className="text-base">Fitness Goals & Equipment</CardTitle>
            </CardHeader>
            <CardContent>
              <Form {...goalsForm}>
                <form onSubmit={goalsForm.handleSubmit(onSaveGoals)} className="space-y-5">
                  <div className="grid grid-cols-2 gap-4">
                    <FormField
                      control={goalsForm.control}
                      name="goal"
                      render={({ field }) => (
                        <FormItem>
                          <FormLabel>Fitness Goal</FormLabel>
                          <Select onValueChange={field.onChange} value={field.value}>
                            <FormControl>
                              <SelectTrigger className="bg-background border-border">
                                <SelectValue />
                              </SelectTrigger>
                            </FormControl>
                            <SelectContent className="bg-card border-border">
                              {FITNESS_GOALS.map((g) => (
                                <SelectItem key={g.value} value={g.value}>{g.label}</SelectItem>
                              ))}
                            </SelectContent>
                          </Select>
                          <FormMessage />
                        </FormItem>
                      )}
                    />
                    <FormField
                      control={goalsForm.control}
                      name="level"
                      render={({ field }) => (
                        <FormItem>
                          <FormLabel>Experience Level</FormLabel>
                          <Select onValueChange={field.onChange} value={field.value}>
                            <FormControl>
                              <SelectTrigger className="bg-background border-border">
                                <SelectValue />
                              </SelectTrigger>
                            </FormControl>
                            <SelectContent className="bg-card border-border">
                              {FITNESS_LEVELS.map((l) => (
                                <SelectItem key={l.value} value={l.value}>{l.label}</SelectItem>
                              ))}
                            </SelectContent>
                          </Select>
                          <FormMessage />
                        </FormItem>
                      )}
                    />
                  </div>

                  <FormField
                    control={goalsForm.control}
                    name="workoutsPerWeek"
                    render={({ field }) => (
                      <FormItem>
                        <div className="flex items-center justify-between">
                          <FormLabel>Workouts per Week</FormLabel>
                          <span className="text-lg font-bold text-primary font-mono">{field.value}</span>
                        </div>
                        <FormControl>
                          <Slider
                            min={1}
                            max={7}
                            step={1}
                            value={[field.value]}
                            onValueChange={(v) => field.onChange(Array.isArray(v) ? v[0] : v)}
                            className="mt-2"
                          />
                        </FormControl>
                        <div className="flex justify-between text-xs text-muted-foreground mt-1">
                          <span>1 day</span>
                          <span>7 days</span>
                        </div>
                        <FormMessage />
                      </FormItem>
                    )}
                  />

                  <FormField
                    control={goalsForm.control}
                    name="equipmentNames"
                    render={({ field }) => (
                      <FormItem>
                        <FormLabel>Available Equipment</FormLabel>
                        <div className="grid grid-cols-2 gap-2 mt-2">
                          {EQUIPMENT_OPTIONS.map((eq) => {
                            const isChecked = field.value?.includes(eq.value) ?? false;
                            return (
                              <label
                                key={eq.value}
                                className="flex items-center gap-2 cursor-pointer"
                              >
                                <Checkbox
                                  checked={isChecked}
                                  onCheckedChange={(checked) => {
                                    const current = field.value ?? [];
                                    if (eq.value === 'None') {
                                      field.onChange(checked ? ['None'] : []);
                                    } else {
                                      field.onChange(
                                        checked
                                          ? [...current.filter((v) => v !== 'None'), eq.value]
                                          : current.filter((v) => v !== eq.value),
                                      );
                                    }
                                  }}
                                  className="border-border data-[state=checked]:bg-primary data-[state=checked]:border-primary"
                                />
                                <span className="text-sm font-normal">{eq.label}</span>
                              </label>
                            );
                          })}
                        </div>
                        <FormMessage />
                      </FormItem>
                    )}
                  />

                  <FormField
                    control={goalsForm.control}
                    name="healthIssues"
                    render={({ field }) => (
                      <FormItem>
                        <FormLabel>Health Issues / Injuries</FormLabel>
                        <FormControl>
                          <textarea
                            className="w-full min-h-[80px] rounded-lg border border-border bg-background px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring resize-none"
                            placeholder="e.g. Lower back pain, knee injury…"
                            {...field}
                          />
                        </FormControl>
                        <FormMessage />
                      </FormItem>
                    )}
                  />

                  <FormField
                    control={goalsForm.control}
                    name="notes"
                    render={({ field }) => (
                      <FormItem>
                        <FormLabel>Additional Notes</FormLabel>
                        <FormControl>
                          <textarea
                            className="w-full min-h-[60px] rounded-lg border border-border bg-background px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring resize-none"
                            placeholder="Anything else…"
                            {...field}
                          />
                        </FormControl>
                        <FormMessage />
                      </FormItem>
                    )}
                  />

                  <Button
                    type="submit"
                    disabled={updateMutation.isPending}
                    className="bg-primary text-primary-foreground hover:bg-primary/90"
                  >
                    {updateMutation.isPending ? 'Saving…' : 'Save Changes'}
                  </Button>
                </form>
              </Form>
            </CardContent>
          </Card>
        </TabsContent>

        {/* ── Security ── */}
        <TabsContent value="security">
          <Card className="bg-card border-border">
            <CardHeader>
              <CardTitle className="text-base">Change Password</CardTitle>
            </CardHeader>
            <CardContent>
              <Form {...passwordForm}>
                <form onSubmit={passwordForm.handleSubmit(onChangePassword)} className="space-y-4 max-w-sm">
                  <FormField
                    control={passwordForm.control}
                    name="currentPassword"
                    render={({ field }) => (
                      <FormItem>
                        <FormLabel>Current Password</FormLabel>
                        <FormControl>
                          <Input type="password" className="bg-background border-border" {...field} />
                        </FormControl>
                        <FormMessage />
                      </FormItem>
                    )}
                  />
                  <FormField
                    control={passwordForm.control}
                    name="newPassword"
                    render={({ field }) => (
                      <FormItem>
                        <FormLabel>New Password</FormLabel>
                        <FormControl>
                          <Input type="password" className="bg-background border-border" {...field} />
                        </FormControl>
                        <FormMessage />
                      </FormItem>
                    )}
                  />
                  <FormField
                    control={passwordForm.control}
                    name="confirmPassword"
                    render={({ field }) => (
                      <FormItem>
                        <FormLabel>Confirm New Password</FormLabel>
                        <FormControl>
                          <Input type="password" className="bg-background border-border" {...field} />
                        </FormControl>
                        <FormMessage />
                      </FormItem>
                    )}
                  />
                  <Button
                    type="submit"
                    disabled={passwordMutation.isPending}
                    className="bg-primary text-primary-foreground hover:bg-primary/90"
                  >
                    {passwordMutation.isPending ? 'Updating…' : 'Change Password'}
                  </Button>
                </form>
              </Form>
            </CardContent>
          </Card>
        </TabsContent>
      </Tabs>
    </PageWrapper>
  );
}
