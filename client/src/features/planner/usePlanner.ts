import { useState, useCallback } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import axios from 'axios';
import { toast } from 'sonner';
import { generateWorkout } from '@/api/plans';
import { updateProfile } from '@/api/profile';
import { useProfileStore } from '@/store/profileStore';
import { equipmentToBitmask } from '@/lib/constants';
import type { WorkoutPlan, WizardData } from '@/types/plan';

function extractApiError(err: unknown): string {
  if (axios.isAxiosError(err)) {
    // the API explains every error, including both 429 cases (per minute and per day)
    const msg = (err.response?.data as { error?: string })?.error;
    if (msg) return msg;
    if (err.response?.status === 429) {
      return 'Too many requests. Please wait before trying again.';
    }
  }
  return 'Something went wrong. Please try again.';
}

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

  const { mutateAsync: saveProfile } = useMutation({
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
  const { mutate: generate, mutateAsync: generateAsync } = generateMutation;

  const handleGenerate = useCallback(
    async (data: WizardData) => {
      setView('generating');

      if (profile) {
        const stableChanged =
          data.goal !== profile.goal ||
          data.level !== profile.level ||
          data.workoutsPerWeek !== profile.workoutsPerWeek;

        if (stableChanged) {
          // the server builds the prompt from the saved profile, so wait for the save
          try {
            await saveProfile({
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
          } catch (err) {
            // generating now would use the stale saved profile and ignore the user's choices
            toast.error(extractApiError(err));
            setView('wizard');
            return;
          }
        }
      }

      const parts: string[] = [];
      const savedEquipment = profile?.availableEquipment ?? [];
      if (
        JSON.stringify([...data.equipmentOverride].sort()) !==
        JSON.stringify([...savedEquipment].sort())
      ) {
        parts.push(`Equipment today: ${data.equipmentOverride.join(', ')}`);
      }
      if (data.sessionNotes.trim()) {
        parts.push(data.sessionNotes.trim());
      }
      const message = parts.length > 0 ? parts.join('. ') : undefined;

      try {
        const result = await generateAsync({ message, basePlanId: undefined });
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
      } catch (err) {
        toast.error(extractApiError(err));
        setView('wizard');
      }
    },
    [profile, generateAsync, queryClient, saveProfile]
  );

  const handleRefine = useCallback(
    (content: string) => {
      const userMsg: ChatMessage = {
        id: crypto.randomUUID(),
        role: 'user',
        content,
      };
      setMessages((prev) => [...prev, userMsg]);

      generate(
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
            toast.error(extractApiError(err));
          },
        }
      );
    },
    [currentPlanId, generate, queryClient]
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
