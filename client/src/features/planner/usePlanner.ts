import { useState, useCallback } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { generateWorkout } from '@/api/plans';
import { updateProfile } from '@/api/profile';
import { useProfileStore } from '@/store/profileStore';
import { equipmentToBitmask } from '@/lib/constants';
import type { WorkoutPlan, WizardData } from '@/types/plan';

export interface ChatMessage {
  id: string;
  role: 'user' | 'assistant';
  content: string;
  plan?: WorkoutPlan | null;
}

type PlannerView = 'wizard' | 'generating' | 'canvas';

export function usePlanner() {
  const [view, setView] = useState<PlannerView>('wizard');
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [currentPlan, setCurrentPlan] = useState<WorkoutPlan | null>(null);
  const [currentPlanId, setCurrentPlanId] = useState<string | null>(null);
  const { profile, setProfile } = useProfileStore();
  const queryClient = useQueryClient();

  const updateProfileMutation = useMutation({
    mutationFn: updateProfile,
    onSuccess: (data) => {
      setProfile(data);
      queryClient.invalidateQueries({ queryKey: ['profile'] });
    },
  });

  const generateMutation = useMutation({
    mutationFn: ({ message, basePlanId }: { message?: string; basePlanId?: string }) =>
      generateWorkout(message, basePlanId),
  });

  const handleGenerate = useCallback(
    async (data: WizardData) => {
      setView('generating');

      if (profile) {
        const stableChanged =
          data.goal !== profile.goal ||
          data.level !== profile.level ||
          data.workoutsPerWeek !== profile.workoutsPerWeek;

        if (stableChanged) {
          updateProfileMutation.mutate({
            firstName: profile.firstName,
            lastName: profile.lastName,
            heightCm: profile.heightCm,
            weightKg: profile.weightKg,
            age: profile.age,
            gender: profile.gender,
            goal: data.goal,
            level: data.level,
            workoutsPerWeek: data.workoutsPerWeek,
            availableEquipment: equipmentToBitmask(profile.availableEquipment),
            healthIssues: profile.healthIssues,
            notes: profile.notes,
          });
        }
      }

      const parts: string[] = [];
      if (
        profile &&
        JSON.stringify([...data.equipmentOverride].sort()) !==
          JSON.stringify([...profile.availableEquipment].sort())
      ) {
        parts.push(`Equipment today: ${data.equipmentOverride.join(', ')}`);
      }
      if (data.sessionNotes.trim()) {
        parts.push(data.sessionNotes.trim());
      }
      const message = parts.length > 0 ? parts.join('. ') : undefined;

      try {
        const result = await generateMutation.mutateAsync({ message, basePlanId: undefined });
        setCurrentPlan(result.plan);
        setCurrentPlanId(result.id);
        queryClient.invalidateQueries({ queryKey: ['history'] });
        setMessages([
          {
            id: crypto.randomUUID(),
            role: 'assistant',
            content: 'Your plan is ready. How would you like to refine it?',
          },
        ]);
        setView('canvas');
      } catch {
        setView('wizard');
      }
    },
    [profile, generateMutation, queryClient, updateProfileMutation]
  );

  const handleRefine = useCallback(
    (content: string) => {
      const userMsg: ChatMessage = {
        id: crypto.randomUUID(),
        role: 'user',
        content,
      };
      setMessages((prev) => [...prev, userMsg]);

      generateMutation.mutate(
        { message: content, basePlanId: currentPlanId ?? undefined },
        {
          onSuccess: (data) => {
            setCurrentPlan(data.plan);
            setCurrentPlanId(data.id);
            queryClient.invalidateQueries({ queryKey: ['history'] });
            setMessages((prev) => [
              ...prev,
              {
                id: crypto.randomUUID(),
                role: 'assistant',
                content: `Here's your updated ${data.plan.planName} — ${data.plan.days.length} training days.`,
              },
            ]);
          },
          onError: (err: unknown) => {
            const isLimitError =
              err instanceof Error && err.message.includes('Daily limit');
            setMessages((prev) => [
              ...prev,
              {
                id: crypto.randomUUID(),
                role: 'assistant',
                content: isLimitError
                  ? "You've reached the 5 generations for today. Come back tomorrow!"
                  : 'Sorry, I ran into an issue generating your plan. Please try again.',
              },
            ]);
          },
        }
      );
    },
    [currentPlanId, generateMutation, queryClient]
  );

  const handleNewPlan = useCallback(() => {
    setView('wizard');
    setCurrentPlan(null);
    setCurrentPlanId(null);
    setMessages([]);
  }, []);

  return {
    view,
    messages,
    currentPlan,
    handleGenerate,
    handleRefine,
    handleNewPlan,
    isGenerating: generateMutation.isPending,
  };
}
