import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { z } from 'zod';
import { useMutation } from '@tanstack/react-query';
import { Dumbbell, ChevronRight, ChevronLeft, Check } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Slider } from '@/components/ui/slider';
import { Card, CardContent, CardHeader, CardTitle, CardDescription } from '@/components/ui/card';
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
import { updateProfile } from '@/api/profile';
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

const schema = z.object({
  firstName: z.string().min(1, 'First name is required'),
  lastName: z.string().min(1, 'Last name is required'),
  heightCm: z.number().min(100, 'Min 100 cm').max(250, 'Max 250 cm'),
  weightKg: z.number().min(30, 'Min 30 kg').max(300, 'Max 300 kg'),
  age: z.number().min(14, 'Must be at least 14').max(80, 'Max 80'),
  gender: z.string().min(1, 'Select a gender'),
  goal: z.string().min(1, 'Select a goal'),
  level: z.string().min(1, 'Select a level'),
  workoutsPerWeek: z.number().min(1).max(7),
  equipmentNames: z.array(z.string()).min(1, 'Select at least one option'),
  healthIssues: z.string(),
  notes: z.string(),
});

type FormValues = z.infer<typeof schema>;

const STEPS = ['Your Info', 'Fitness Goal', 'Equipment & Schedule', 'Health Notes'];

export function SetupWizard() {
  const navigate = useNavigate();
  const { setProfile } = useProfileStore();
  const [step, setStep] = useState(0);
  const [transitioning, setTransitioning] = useState(false);

  const form = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: {
      firstName: '',
      lastName: '',
      heightCm: 175,
      weightKg: 70,
      age: 25,
      gender: '',
      goal: '',
      level: '',
      workoutsPerWeek: 3,
      equipmentNames: ['None'],
      healthIssues: '',
      notes: '',
    },
  });

  const mutation = useMutation({
    mutationFn: (values: FormValues) =>
      updateProfile({
        firstName: values.firstName,
        lastName: values.lastName,
        heightCm: values.heightCm,
        weightKg: values.weightKg,
        age: values.age,
        gender: values.gender,
        goal: values.goal as FitnessGoal,
        level: values.level as FitnessLevel,
        availableEquipment: equipmentToBitmask(values.equipmentNames),
        workoutsPerWeek: values.workoutsPerWeek,
        healthIssues: values.healthIssues,
        notes: values.notes,
      }),
    onSuccess: (data) => {
      setProfile(data);
      toast.success('Profile set up! Welcome to Outwork.');
      navigate('/dashboard');
    },
    onError: () => {
      toast.error('Failed to save profile. Check your values and try again.');
    },
  });

  const stepFields: Record<number, (keyof FormValues)[]> = {
    0: ['firstName', 'lastName', 'heightCm', 'weightKg', 'age', 'gender'],
    1: ['goal', 'level'],
    2: ['workoutsPerWeek', 'equipmentNames'],
    3: ['healthIssues', 'notes'],
  };

  async function nextStep() {
    const valid = await form.trigger(stepFields[step]);
    if (valid) {
      setTransitioning(true);
      setStep((s) => s + 1);
      // Re-enable after the browser has painted the new step
      requestAnimationFrame(() => setTransitioning(false));
    }
  }

  function onSubmit(values: FormValues) {
    mutation.mutate(values);
  }

  return (
    <div className="flex min-h-screen items-center justify-center bg-background p-4">
      <div className="w-full max-w-lg space-y-6">
        {/* Logo */}
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary">
            <Dumbbell className="h-5 w-5 text-primary-foreground" />
          </div>
          <span className="text-xl font-bold">Outwork</span>
        </div>

        {/* Progress bar */}
        <div className="space-y-2">
          <div className="flex justify-between text-xs text-muted-foreground">
            <span>Step {step + 1} of {STEPS.length}</span>
            <span>{STEPS[step]}</span>
          </div>
          <div className="flex gap-1">
            {STEPS.map((_, i) => (
              <div
                key={i}
                className="h-1 flex-1 rounded-full transition-colors"
                style={{ background: i <= step ? '#c8f135' : '#2a2a2a' }}
              />
            ))}
          </div>
        </div>

        <Card className="border-border bg-card">
          <CardHeader>
            <CardTitle>{STEPS[step]}</CardTitle>
            <CardDescription>
              {step === 0 && 'Tell us who you are and your body metrics.'}
              {step === 1 && "What are you training for? We'll tailor workouts to your goal."}
              {step === 2 && 'What equipment do you have and how often do you train?'}
              {step === 3 && 'Any injuries or health conditions we should know about? (optional)'}
            </CardDescription>
          </CardHeader>
          <CardContent>
            <Form {...form}>
              <form
                onSubmit={(e) => e.preventDefault()}
                className="space-y-5"
              >

                {/* Step 0 — Your Info */}
                {step === 0 && (
                  <div className="space-y-4">
                    <div className="grid grid-cols-2 gap-4">
                      <FormField
                        control={form.control}
                        name="firstName"
                        render={({ field }) => (
                          <FormItem>
                            <FormLabel>First Name</FormLabel>
                            <FormControl>
                              <Input placeholder="John" className="bg-background" {...field} />
                            </FormControl>
                            <FormMessage />
                          </FormItem>
                        )}
                      />
                      <FormField
                        control={form.control}
                        name="lastName"
                        render={({ field }) => (
                          <FormItem>
                            <FormLabel>Last Name</FormLabel>
                            <FormControl>
                              <Input placeholder="Doe" className="bg-background" {...field} />
                            </FormControl>
                            <FormMessage />
                          </FormItem>
                        )}
                      />
                    </div>
                    <div className="grid grid-cols-3 gap-4">
                      <FormField
                        control={form.control}
                        name="heightCm"
                        render={({ field }) => (
                          <FormItem>
                            <FormLabel>Height (cm)</FormLabel>
                            <FormControl>
                              <Input
                                type="number"
                                className="bg-background"
                                value={field.value}
                                onChange={(e) => field.onChange(e.target.valueAsNumber)}
                              />
                            </FormControl>
                            <FormMessage />
                          </FormItem>
                        )}
                      />
                      <FormField
                        control={form.control}
                        name="weightKg"
                        render={({ field }) => (
                          <FormItem>
                            <FormLabel>Weight (kg)</FormLabel>
                            <FormControl>
                              <Input
                                type="number"
                                step="0.1"
                                className="bg-background"
                                value={field.value}
                                onChange={(e) => field.onChange(e.target.valueAsNumber)}
                              />
                            </FormControl>
                            <FormMessage />
                          </FormItem>
                        )}
                      />
                      <FormField
                        control={form.control}
                        name="age"
                        render={({ field }) => (
                          <FormItem>
                            <FormLabel>Age</FormLabel>
                            <FormControl>
                              <Input
                                type="number"
                                className="bg-background"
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
                      control={form.control}
                      name="gender"
                      render={({ field }) => (
                        <FormItem>
                          <FormLabel>Gender</FormLabel>
                          <Select onValueChange={field.onChange} defaultValue={field.value}>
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
                  </div>
                )}

                {/* Step 1 — Fitness Goal & Level */}
                {step === 1 && (
                  <div className="space-y-4">
                    <FormField
                      control={form.control}
                      name="goal"
                      render={({ field }) => (
                        <FormItem>
                          <FormLabel>Fitness Goal</FormLabel>
                          <Select onValueChange={field.onChange} defaultValue={field.value}>
                            <FormControl>
                              <SelectTrigger className="bg-background border-border">
                                <SelectValue placeholder="Select your goal" />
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
                      control={form.control}
                      name="level"
                      render={({ field }) => (
                        <FormItem>
                          <FormLabel>Experience Level</FormLabel>
                          <Select onValueChange={field.onChange} defaultValue={field.value}>
                            <FormControl>
                              <SelectTrigger className="bg-background border-border">
                                <SelectValue placeholder="Select your level" />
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
                )}

                {/* Step 2 — Equipment & Schedule */}
                {step === 2 && (
                  <div className="space-y-5">
                    <FormField
                      control={form.control}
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
                      control={form.control}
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
                  </div>
                )}

                {/* Step 3 — Health Notes */}
                {step === 3 && (
                  <div className="space-y-4">
                    <FormField
                      control={form.control}
                      name="healthIssues"
                      render={({ field }) => (
                        <FormItem>
                          <FormLabel>Health Issues / Injuries</FormLabel>
                          <FormControl>
                            <textarea
                              className="w-full min-h-[100px] rounded-lg border border-border bg-background px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring resize-none"
                              placeholder="e.g. Lower back pain, knee injury, avoid jumping…"
                              {...field}
                            />
                          </FormControl>
                          <FormMessage />
                        </FormItem>
                      )}
                    />
                    <FormField
                      control={form.control}
                      name="notes"
                      render={({ field }) => (
                        <FormItem>
                          <FormLabel>Additional Notes</FormLabel>
                          <FormControl>
                            <textarea
                              className="w-full min-h-[80px] rounded-lg border border-border bg-background px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring resize-none"
                              placeholder="Anything else we should know…"
                              {...field}
                            />
                          </FormControl>
                          <FormMessage />
                        </FormItem>
                      )}
                    />
                  </div>
                )}

                {/* Navigation */}
                <div className="flex justify-between pt-2">
                  <Button
                    type="button"
                    variant="ghost"
                    onClick={() => setStep((s) => s - 1)}
                    disabled={step === 0}
                    className="gap-2"
                  >
                    <ChevronLeft className="h-4 w-4" /> Back
                  </Button>

                  {step < STEPS.length - 1 ? (
                    <Button
                      type="button"
                      onClick={nextStep}
                      className="bg-primary text-primary-foreground hover:bg-primary/90 gap-2"
                    >
                      Next <ChevronRight className="h-4 w-4" />
                    </Button>
                  ) : (
                    <Button
                      type="button"
                      onClick={form.handleSubmit(onSubmit)}
                      className="bg-primary text-primary-foreground hover:bg-primary/90 gap-2"
                      disabled={mutation.isPending || transitioning}
                    >
                      {mutation.isPending
                        ? 'Saving…'
                        : <><Check className="h-4 w-4" /> Complete Setup</>
                      }
                    </Button>
                  )}
                </div>
              </form>
            </Form>
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
