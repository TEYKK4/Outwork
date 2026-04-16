import { History, Clock, Repeat } from 'lucide-react';
import { Link } from 'react-router-dom';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from '@/components/ui/accordion';
import type { WorkoutPlan } from '@/types/plan';

interface PlanViewerProps {
  plan: WorkoutPlan | null;
  onNewPlan: () => void;
}

export function PlanViewer({ plan, onNewPlan }: PlanViewerProps) {
  if (!plan) {
    return (
      <div className="flex h-full items-center justify-center text-center p-8">
        <div className="space-y-3 max-w-xs">
          <div className="text-4xl">📋</div>
          <h3 className="text-base font-semibold">Your plan appears here</h3>
          <p className="text-sm text-muted-foreground">
            Once the AI generates a plan, you&apos;ll see the full workout breakdown on this side.
          </p>
        </div>
      </div>
    );
  }

  return (
    <div className="flex flex-col h-full">
      {/* Plan header */}
      <div className="p-4 border-b border-border space-y-3">
        <div>
          <h2 className="text-lg font-bold">{plan.planName}</h2>
          <p className="text-sm text-muted-foreground">{plan.days.length} training days</p>
        </div>
        <div className="flex items-center gap-2">
          <Link
            to="/history"
            className="inline-flex items-center gap-1.5 text-sm text-muted-foreground hover:text-foreground transition-colors"
          >
            <History className="h-3.5 w-3.5" />
            History
          </Link>
          <Button onClick={onNewPlan} size="sm" variant="ghost">
            New Plan
          </Button>
        </div>
      </div>

      {/* Days accordion */}
      <div className="flex-1 overflow-y-auto p-4">
        {/* eslint-disable-next-line @typescript-eslint/no-explicit-any */}
        <Accordion {...({ openMultiple: true } as any)} className="space-y-2">
          {plan.days.map((day, i) => (
            <AccordionItem
              key={i}
              value={`day-${i}`}
              className="border border-border rounded-lg bg-card overflow-hidden"
            >
              <AccordionTrigger className="px-4 py-3 hover:no-underline hover:bg-muted/20 data-[state=open]:bg-primary/5">
                <div className="flex items-center gap-3 text-left">
                  <Badge className="bg-primary/20 text-primary border-primary/30 text-xs font-mono w-14 justify-center">
                    Day {day.dayNumber}
                  </Badge>
                  <div>
                    <p className="text-sm font-semibold">{day.focus}</p>
                    <p className="text-xs text-muted-foreground">{day.exercises.length} exercises</p>
                  </div>
                </div>
              </AccordionTrigger>
              <AccordionContent className="px-4 pb-4">
                <div className="space-y-2 pt-2">
                  {day.exercises.map((ex, j) => (
                    <div
                      key={j}
                      className="rounded-lg bg-background border border-border/50 px-4 py-3 space-y-1"
                    >
                      <p className="text-sm font-semibold text-foreground">{ex.name}</p>
                      <div className="flex items-center gap-3 text-xs text-muted-foreground">
                        <span className="flex items-center gap-1">
                          <Repeat className="h-3 w-3" />
                          {ex.sets} × {ex.reps}
                        </span>
                        {ex.restSeconds > 0 && (
                          <span className="flex items-center gap-1">
                            <Clock className="h-3 w-3" />
                            {ex.restSeconds}s rest
                          </span>
                        )}
                      </div>
                      {ex.notes && (
                        <p className="text-xs text-muted-foreground/80 italic">{ex.notes}</p>
                      )}
                    </div>
                  ))}
                </div>
              </AccordionContent>
            </AccordionItem>
          ))}
        </Accordion>
      </div>
    </div>
  );
}
