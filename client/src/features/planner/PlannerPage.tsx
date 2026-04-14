import { ChatThread } from './ChatThread';
import { PlanViewer } from './PlanViewer';
import { usePlanner } from './usePlanner';

export function PlannerPage() {
  const { messages, currentPlan, sendMessage, handleViewHistory, isGenerating } = usePlanner();

  return (
    <div className="flex h-[calc(100vh-3.5rem)] overflow-hidden">
      {/* Chat — 60% */}
      <div className="flex flex-col w-full md:w-[60%] border-r border-border">
        <div className="px-4 py-3 border-b border-border">
          <h1 className="text-base font-semibold">AI Planner</h1>
          <p className="text-xs text-muted-foreground">
            Describe your goals and get a personalized workout plan. Send follow-up messages to modify it.
          </p>
        </div>
        <div className="flex-1 min-h-0">
          <ChatThread
            messages={messages}
            isGenerating={isGenerating}
            onSend={sendMessage}
          />
        </div>
      </div>

      {/* Plan Viewer — 40%, hidden on mobile */}
      <div className="hidden md:flex flex-col flex-1 min-w-0 bg-card/30">
        <div className="px-4 py-3 border-b border-border">
          <h2 className="text-base font-semibold">Workout Plan</h2>
          <p className="text-xs text-muted-foreground">Generated plan preview</p>
        </div>
        <div className="flex-1 min-h-0 overflow-hidden">
          <PlanViewer
            plan={currentPlan}
            onViewHistory={handleViewHistory}
          />
        </div>
      </div>
    </div>
  );
}
