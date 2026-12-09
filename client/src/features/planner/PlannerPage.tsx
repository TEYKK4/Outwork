import { useProfileStore } from '@/store/profileStore';
import { PageWrapper } from '@/components/shared/PageWrapper';
import { usePlanner } from './usePlanner';
import { PlannerWizard } from './PlannerWizard';
import { PlanViewer } from './PlanViewer';
import { RefineDrawer } from './RefineDrawer';
import type { WizardData } from '@/types/plan';

export function PlannerPage() {
  const { view, currentPlan, messages, handleGenerate, handleNewPlan, handleRefine, isGenerating } =
    usePlanner();
  const profile = useProfileStore((s) => s.profile);

  const defaultValues: WizardData = {
    goal: profile?.goal ?? 'MuscleGain',
    level: profile?.level ?? 'Beginner',
    // || also replaces 0, which older profiles stored before the 1–7 rule
    workoutsPerWeek: profile?.workoutsPerWeek || 3,
    equipmentOverride: profile?.availableEquipment ?? [],
    sessionNotes: '',
  };

  if (view === 'wizard' || view === 'generating') {
    return (
      <PageWrapper title="AI Planner">
        <PlannerWizard
          key={profile ? 'profile' : 'no-profile'}
          defaultValues={defaultValues}
          onGenerate={handleGenerate}
          isGenerating={view === 'generating'}
        />
      </PageWrapper>
    );
  }

  return (
    <div className="flex flex-col h-[calc(100vh-3.5rem)]">
      <PlanViewer plan={currentPlan} onNewPlan={handleNewPlan} />
      <RefineDrawer messages={messages} isGenerating={isGenerating} onSend={handleRefine} />
    </div>
  );
}
