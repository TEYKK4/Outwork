import { useNavigate } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { Sparkles, Flame, CalendarCheck, Dumbbell } from 'lucide-react';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { PageWrapper } from '@/components/shared/PageWrapper';
import { LoadingSkeleton } from '@/components/shared/LoadingSkeleton';
import { ErrorAlert } from '@/components/shared/ErrorAlert';
import { useProfileStore } from '@/store/profileStore';
import { getHistory, getWeeklyStats } from '@/api/workouts';

function getGreeting() {
  const h = new Date().getHours();
  if (h < 12) return 'Good morning';
  if (h < 18) return 'Good afternoon';
  return 'Good evening';
}

export function DashboardPage() {
  const navigate = useNavigate();
  const { profile } = useProfileStore();

  const stats = useQuery({ queryKey: ['weeklyStats'], queryFn: getWeeklyStats });
  const history = useQuery({
    queryKey: ['history', { page: 1, pageSize: 3 }],
    queryFn: () => getHistory({ page: 1, pageSize: 3 }),
  });

  if (stats.isLoading || history.isLoading) {
    return <LoadingSkeleton />;
  }

  if (stats.error) {
    return (
      <PageWrapper title="Dashboard">
        <ErrorAlert message="Failed to load dashboard data." />
      </PageWrapper>
    );
  }

  const weekStats = stats.data;
  const recentWorkouts = history.data?.items ?? [];
  const lastPlan = recentWorkouts[0] ?? null;

  return (
    <PageWrapper title="Dashboard">
      {/* Greeting */}
      <div className="flex items-center gap-3 flex-wrap">
        <h2 className="text-3xl font-bold tracking-tight">
          {getGreeting()},{' '}
          <span className="text-primary">{profile?.firstName ?? 'Athlete'}</span>
        </h2>
      </div>

      {/* Stat Cards */}
      <div className="grid gap-4 grid-cols-1 sm:grid-cols-3">
        <Card className="bg-card border-border">
          <CardHeader className="flex flex-row items-center justify-between pb-2">
            <CardTitle className="text-sm font-medium text-muted-foreground">
              Workouts This Week
            </CardTitle>
            <CalendarCheck className="h-4 w-4 text-primary" />
          </CardHeader>
          <CardContent>
            <p className="text-4xl font-bold font-mono text-foreground">
              {weekStats?.thisWeek ?? 0}
            </p>
          </CardContent>
        </Card>

        <Card className="bg-card border-border">
          <CardHeader className="flex flex-row items-center justify-between pb-2">
            <CardTitle className="text-sm font-medium text-muted-foreground">
              Current Streak
            </CardTitle>
            <Flame className="h-4 w-4 text-primary" />
          </CardHeader>
          <CardContent>
            <p className="text-4xl font-bold font-mono text-foreground">
              {weekStats?.streak ?? 0}
              <span className="text-base font-normal text-muted-foreground ml-1">days</span>
            </p>
          </CardContent>
        </Card>

        <Card className="bg-card border-border">
          <CardHeader className="flex flex-row items-center justify-between pb-2">
            <CardTitle className="text-sm font-medium text-muted-foreground">
              Last Plan
            </CardTitle>
            <Dumbbell className="h-4 w-4 text-primary" />
          </CardHeader>
          <CardContent>
            <p className="text-lg font-semibold text-foreground truncate">
              {lastPlan?.planName ?? '—'}
            </p>
            {lastPlan && (
              <p className="text-xs text-muted-foreground mt-0.5">
                {lastPlan.dayCount} days
              </p>
            )}
          </CardContent>
        </Card>
      </div>

      {/* Recent Activity or CTA */}
      {recentWorkouts.length > 0 ? (
        <Card className="bg-card border-border">
          <CardHeader>
            <CardTitle className="text-base">Recent Activity</CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            {recentWorkouts.map((workout) => (
              <div
                key={workout.id}
                className="flex items-center justify-between rounded-lg bg-background/60 px-4 py-3 border border-border/50"
              >
                <div>
                  <p className="text-sm font-medium">{workout.planName}</p>
                  <p className="text-xs text-muted-foreground">
                    {new Date(workout.generatedAt).toLocaleDateString('en-US', {
                      weekday: 'short',
                      month: 'short',
                      day: 'numeric',
                    })}
                  </p>
                </div>
                <div className="text-right">
                  <p className="text-sm font-mono text-primary">{workout.dayCount} days</p>
                </div>
              </div>
            ))}
          </CardContent>
        </Card>
      ) : (
        <Card className="bg-card border-border border-dashed">
          <CardContent className="flex flex-col items-center gap-4 py-12">
            <div className="flex h-16 w-16 items-center justify-center rounded-2xl bg-primary/10">
              <Sparkles className="h-8 w-8 text-primary" />
            </div>
            <div className="text-center">
              <h3 className="text-lg font-semibold">No workouts yet</h3>
              <p className="text-sm text-muted-foreground mt-1">
                Let our AI create a personalized workout plan just for you.
              </p>
            </div>
            <Button
              onClick={() => navigate('/planner')}
              className="bg-primary text-primary-foreground hover:bg-primary/90 gap-2 font-semibold"
            >
              <Sparkles className="h-4 w-4" />
              Generate your first plan
            </Button>
          </CardContent>
        </Card>
      )}
    </PageWrapper>
  );
}
