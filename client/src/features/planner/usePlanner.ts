import { useState, useCallback } from 'react';
import { useNavigate } from 'react-router-dom';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { generateWorkout } from '@/api/plans';
import type { WorkoutPlan } from '@/types/plan';

export interface ChatMessage {
  id: string;
  role: 'user' | 'assistant';
  content: string;
  plan?: WorkoutPlan | null;
}

export function usePlanner() {
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [currentPlan, setCurrentPlan] = useState<WorkoutPlan | null>(null);
  const [currentPlanId, setCurrentPlanId] = useState<string | null>(null);
  const navigate = useNavigate();
  const queryClient = useQueryClient();

  const generateMutation = useMutation({
    mutationFn: ({ message, basePlanId }: { message: string; basePlanId?: string }) =>
      generateWorkout(message, basePlanId),
    onSuccess: (data) => {
      const plan = data.plan;
      setCurrentPlan(plan);
      setCurrentPlanId(data.id);

      const assistantMsg: ChatMessage = {
        id: crypto.randomUUID(),
        role: 'assistant',
        content: `Here's your ${plan.planName} — ${plan.days.length} training days.`,
        plan,
      };
      setMessages((prev) => [...prev, assistantMsg]);
      queryClient.invalidateQueries({ queryKey: ['history'] });
    },
    onError: (err: unknown) => {
      const isLimitError =
        err instanceof Error && err.message.includes('Daily limit');
      const content = isLimitError
        ? "You've reached the 5 generations for today. Come back tomorrow!"
        : 'Sorry, I ran into an issue generating your plan. Please try again.';
      const errMsg: ChatMessage = {
        id: crypto.randomUUID(),
        role: 'assistant',
        content,
      };
      setMessages((prev) => [...prev, errMsg]);
    },
  });

  const sendMessage = useCallback(
    (content: string) => {
      const userMsg: ChatMessage = {
        id: crypto.randomUUID(),
        role: 'user',
        content,
      };
      setMessages((prev) => [...prev, userMsg]);

      generateMutation.mutate({
        message: content,
        basePlanId: currentPlanId ?? undefined,
      });
    },
    [currentPlanId, generateMutation]
  );

  const handleViewHistory = useCallback(() => {
    navigate('/history');
  }, [navigate]);

  return {
    messages,
    currentPlan,
    sendMessage,
    handleViewHistory,
    isGenerating: generateMutation.isPending,
  };
}
