import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { ChevronDown, ChevronRight, Clock, Repeat, Trash2, X } from 'lucide-react';
import { toast } from 'sonner';
import { PageWrapper } from '@/components/shared/PageWrapper';
import { LoadingSkeleton } from '@/components/shared/LoadingSkeleton';
import { ErrorAlert } from '@/components/shared/ErrorAlert';
import { Card, CardContent } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import { getHistory, getSession, setFeedback, deleteWorkout } from '@/api/workouts';
import { cn } from '@/lib/utils';
import type { FeedbackRating, WorkoutSummary } from '@/types/workout';
import type { WorkoutResponse } from '@/types/plan';

const FEEDBACK_LABELS: Record<FeedbackRating, string> = {
  TooEasy: 'Too Easy',
  JustRight: 'Just Right',
  TooHard: 'Too Hard',
};

const FEEDBACK_COLORS: Record<FeedbackRating, string> = {
  TooEasy: 'bg-blue-500/20 text-blue-400 border-blue-500/30',
  JustRight: 'bg-primary/20 text-primary border-primary/30',
  TooHard: 'bg-red-500/20 text-red-400 border-red-500/30',
};

export function HistoryPage() {
  const [expandedId, setExpandedId] = useState<string | null>(null);
  const [expandedData, setExpandedData] = useState<Record<string, WorkoutResponse>>({});
  const [page, setPage] = useState(1);
  const [deletePendingId, setDeletePendingId] = useState<string | null>(null);
  const pageSize = 10;
  const queryClient = useQueryClient();

  const { data, isLoading, error } = useQuery({
    queryKey: ['history', { page, pageSize }],
    queryFn: () => getHistory({ page, pageSize }),
  });

  // The API returns no total, so a full page is followed by a look at the next one.
  const isFullPage = data?.items.length === pageSize;
  const { data: nextData } = useQuery({
    queryKey: ['history', { page: page + 1, pageSize }],
    queryFn: () => getHistory({ page: page + 1, pageSize }),
    enabled: isFullPage,
  });
  const hasNextPage = isFullPage && (nextData?.items.length ?? 0) > 0;

  // Deleting the only plan on the last page leaves it empty: step back.
  if (data?.items.length === 0 && page > 1) setPage(page - 1);

  const feedbackMutation = useMutation({
    mutationFn: ({ id, rating }: { id: string; rating: FeedbackRating }) =>
      setFeedback(id, rating),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['history'] });
    },
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => deleteWorkout(id),
    onSuccess: (_data, id) => {
      setDeletePendingId(null);
      if (expandedId === id) setExpandedId(null);
      setExpandedData((prev) => { const next = { ...prev }; delete next[id]; return next; });
      queryClient.invalidateQueries({ queryKey: ['history'] });
    },
    onError: () => {
      setDeletePendingId(null);
      toast.error('Could not delete the workout. Please try again.');
    },
  });

  if (isLoading) return <LoadingSkeleton />;
  if (error) {
    return (
      <PageWrapper title="History">
        <ErrorAlert message="Failed to load workout history." />
      </PageWrapper>
    );
  }

  const summaries = data?.items ?? [];

  async function toggleExpand(id: string) {
    if (expandedId === id) {
      setExpandedId(null);
      return;
    }
    setExpandedId(id);
    if (!expandedData[id]) {
      const session = await getSession(id);
      setExpandedData((prev) => ({ ...prev, [id]: session }));
    }
  }

  function renderFeedback(summary: WorkoutSummary) {
    return summary.feedback != null ? (
      <Badge
        variant="outline"
        className={cn('text-xs', FEEDBACK_COLORS[summary.feedback])}
      >
        {FEEDBACK_LABELS[summary.feedback]}
      </Badge>
    ) : (
      <div className="flex flex-wrap gap-1">
        {(['TooEasy', 'JustRight', 'TooHard'] as const).map((rating) => (
          <Button
            key={rating}
            variant="outline"
            size="sm"
            className="h-6 text-xs px-2 border-border hover:border-primary hover:text-primary"
            disabled={feedbackMutation.isPending}
            onClick={() => feedbackMutation.mutate({ id: summary.id, rating })}
          >
            {FEEDBACK_LABELS[rating]}
          </Button>
        ))}
      </div>
    );
  }

  return (
    <PageWrapper title="Workout History">
      {summaries.length === 0 ? (
        <Card className="bg-card border-border">
          <CardContent className="py-16 text-center">
            <p className="text-muted-foreground">No workouts generated yet.</p>
          </CardContent>
        </Card>
      ) : (
        <Card className="bg-card border-border overflow-hidden">
          <Table>
            <TableHeader>
              <TableRow className="border-border hover:bg-transparent">
                <TableHead className="w-8" />
                <TableHead>Date</TableHead>
                <TableHead>Plan</TableHead>
                <TableHead className="hidden sm:table-cell">Days</TableHead>
                <TableHead className="hidden md:table-cell">Feedback</TableHead>
                <TableHead className="w-8" />
              </TableRow>
            </TableHeader>
            <TableBody>
              {summaries.map((summary) => (
                <>
                  <TableRow
                    key={summary.id}
                    className={cn(
                      'border-border cursor-pointer hover:bg-muted/30 transition-colors',
                      expandedId === summary.id && 'bg-muted/20'
                    )}
                    onClick={() => toggleExpand(summary.id)}
                  >
                    <TableCell className="p-3">
                      {expandedId === summary.id ? (
                        <ChevronDown className="h-4 w-4 text-primary" />
                      ) : (
                        <ChevronRight className="h-4 w-4 text-muted-foreground" />
                      )}
                    </TableCell>
                    <TableCell className="text-sm font-medium whitespace-normal md:whitespace-nowrap">
                      {new Date(summary.generatedAt).toLocaleDateString('en-US', {
                        weekday: 'short',
                        month: 'short',
                        day: 'numeric',
                        year: 'numeric',
                      })}
                    </TableCell>
                    <TableCell className="whitespace-normal md:whitespace-nowrap">
                      <span className="text-sm">{summary.planName}</span>
                      {/* The feedback column does not fit on a phone, so it moves under the name. */}
                      <div className="mt-2 md:hidden" onClick={(e) => e.stopPropagation()}>
                        {renderFeedback(summary)}
                      </div>
                    </TableCell>
                    <TableCell className="hidden sm:table-cell">
                      <Badge variant="outline" className="border-border font-mono text-xs">
                        {summary.dayCount} days
                      </Badge>
                    </TableCell>
                    <TableCell className="hidden md:table-cell" onClick={(e) => e.stopPropagation()}>
                      {renderFeedback(summary)}
                    </TableCell>
                    <TableCell className="p-2 text-right" onClick={(e) => e.stopPropagation()}>
                      {deletePendingId === summary.id ? (
                        <div className="flex items-center gap-1 justify-end">
                          <Button
                            variant="destructive"
                            size="sm"
                            className="h-6 text-xs px-2"
                            disabled={deleteMutation.isPending}
                            onClick={() => deleteMutation.mutate(summary.id)}
                          >
                            Delete
                          </Button>
                          <Button
                            variant="ghost"
                            size="sm"
                            className="h-6 w-6 p-0"
                            onClick={() => setDeletePendingId(null)}
                          >
                            <X className="h-3 w-3" />
                          </Button>
                        </div>
                      ) : (
                        <Button
                          variant="ghost"
                          size="sm"
                          className="h-6 w-6 p-0 text-muted-foreground hover:text-destructive"
                          onClick={() => setDeletePendingId(summary.id)}
                        >
                          <Trash2 className="h-3.5 w-3.5" />
                        </Button>
                      )}
                    </TableCell>
                  </TableRow>

                  {/* Expanded row */}
                  {expandedId === summary.id && (
                    <TableRow key={`${summary.id}-expand`} className="border-border hover:bg-transparent">
                      <TableCell colSpan={6} className="p-0">
                        <div className="px-6 py-4 bg-background/40 border-t border-border/50">
                          {expandedData[summary.id] ? (
                            <div className="space-y-4">
                              {expandedData[summary.id].plan.days.map((day, i) => (
                                <div key={i}>
                                  <p className="text-xs font-semibold text-primary mb-2">
                                    Day {day.dayNumber} — {day.focus}
                                  </p>
                                  <div className="space-y-1">
                                    {day.exercises.map((ex, j) => (
                                      <div key={j} className="flex items-center gap-3 text-sm">
                                        <span className="font-medium flex-1">{ex.name}</span>
                                        <span className="text-muted-foreground font-mono text-xs flex items-center gap-1">
                                          <Repeat className="h-3 w-3" />
                                          {ex.sets} × {ex.reps}
                                        </span>
                                        {ex.restSeconds > 0 && (
                                          <span className="text-muted-foreground font-mono text-xs flex items-center gap-1">
                                            <Clock className="h-3 w-3" />
                                            {ex.restSeconds}s
                                          </span>
                                        )}
                                      </div>
                                    ))}
                                  </div>
                                </div>
                              ))}
                            </div>
                          ) : (
                            <p className="text-sm text-muted-foreground">Loading…</p>
                          )}
                        </div>
                      </TableCell>
                    </TableRow>
                  )}
                </>
              ))}
            </TableBody>
          </Table>

          {/* Pagination */}
          {(page > 1 || hasNextPage) && (
            <div className="flex items-center justify-between px-4 py-3 border-t border-border">
              <p className="text-xs text-muted-foreground">
                Page {page}
              </p>
              <div className="flex gap-2">
                <button
                  onClick={() => setPage((p) => Math.max(1, p - 1))}
                  disabled={page === 1}
                  className="text-xs px-3 py-1.5 rounded-md border border-border disabled:opacity-40 hover:border-primary hover:text-primary transition-colors"
                >
                  Previous
                </button>
                <button
                  onClick={() => setPage((p) => p + 1)}
                  disabled={!hasNextPage}
                  className="text-xs px-3 py-1.5 rounded-md border border-border disabled:opacity-40 hover:border-primary hover:text-primary transition-colors"
                >
                  Next
                </button>
              </div>
            </div>
          )}
        </Card>
      )}
    </PageWrapper>
  );
}
