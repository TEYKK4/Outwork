import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import {
  LineChart,
  Line,
  BarChart,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  ResponsiveContainer,
} from 'recharts';
import { PlusCircle, TrendingDown, TrendingUp, Minus } from 'lucide-react';
import { PageWrapper } from '@/components/shared/PageWrapper';
import { LoadingSkeleton } from '@/components/shared/LoadingSkeleton';
import { ErrorAlert } from '@/components/shared/ErrorAlert';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Button } from '@/components/ui/button';
import { getWeightLog, addWeightEntry, getProgressStats } from '@/api/progress';
import { toast } from 'sonner';
import axios from 'axios';

const CHART_STYLE = {
  backgroundColor: 'transparent',
  strokeDasharray: '3 3',
};

export function ProgressPage() {
  const queryClient = useQueryClient();
  const [weightInput, setWeightInput] = useState('');
  const [dateInput, setDateInput] = useState(() => new Date().toISOString().split('T')[0]);

  const weightLog = useQuery({ queryKey: ['weightLog'], queryFn: getWeightLog });
  const stats = useQuery({ queryKey: ['progressStats'], queryFn: getProgressStats });

  const addEntry = useMutation({
    mutationFn: addWeightEntry,
    onSuccess: () => {
      toast.success('Weight entry added.');
      setWeightInput('');
      queryClient.invalidateQueries({ queryKey: ['weightLog'] });
      queryClient.invalidateQueries({ queryKey: ['progressStats'] });
    },
    onError: (err) => {
      if (axios.isAxiosError(err)) {
        toast.error(err.response?.data?.error ?? 'Failed to add entry.');
      } else {
        toast.error('Failed to add entry.');
      }
    },
  });

  if (weightLog.isLoading || stats.isLoading) return <LoadingSkeleton />;
  if (weightLog.error || stats.error) {
    return (
      <PageWrapper title="Progress">
        <ErrorAlert message="Failed to load progress data." />
      </PageWrapper>
    );
  }

  const entries = (weightLog.data ?? [])
    .slice()
    .sort((a, b) => new Date(a.recordedOn).getTime() - new Date(b.recordedOn).getTime());

  const chartData = entries.map((e) => ({
    date: new Date(e.recordedOn).toLocaleDateString('en-US', { month: 'short', day: 'numeric' }),
    weight: e.weightKg,
  }));

  const weeklyData = (stats.data?.weeklyWorkouts ?? []).map((w) => ({
    week: new Date(w.weekStart).toLocaleDateString('en-US', { month: 'short', day: 'numeric' }),
    count: w.count,
  }));

  const { startingWeight, currentWeight, totalChange } = stats.data ?? {};

  function handleAdd() {
    const w = parseFloat(weightInput);
    if (!w || w < 20 || w > 500) {
      toast.error('Enter a valid weight (20–500 kg).');
      return;
    }
    addEntry.mutate({ weightKg: w, recordedOn: dateInput });
  }

  function renderChange() {
    if (totalChange == null) return null;
    const icon =
      totalChange < 0 ? (
        <TrendingDown className="h-4 w-4 text-green-400" />
      ) : totalChange > 0 ? (
        <TrendingUp className="h-4 w-4 text-red-400" />
      ) : (
        <Minus className="h-4 w-4 text-muted-foreground" />
      );
    const color =
      totalChange < 0 ? 'text-green-400' : totalChange > 0 ? 'text-red-400' : 'text-muted-foreground';
    return (
      <span className={`flex items-center gap-1 font-mono ${color}`}>
        {icon}
        {totalChange > 0 ? '+' : ''}
        {totalChange.toFixed(1)} kg
      </span>
    );
  }

  return (
    <PageWrapper title="Progress">
      {/* Add weight entry */}
      <Card className="bg-card border-border">
        <CardHeader>
          <CardTitle className="text-base">Log Weight</CardTitle>
        </CardHeader>
        <CardContent>
          <div className="flex gap-3 flex-wrap">
            <Input
              type="number"
              step="0.1"
              placeholder="Weight (kg)"
              value={weightInput}
              onChange={(e) => setWeightInput(e.target.value)}
              className="bg-background border-border w-40"
            />
            <Input
              type="date"
              value={dateInput}
              onChange={(e) => setDateInput(e.target.value)}
              className="bg-background border-border w-44"
            />
            <Button
              onClick={handleAdd}
              disabled={addEntry.isPending}
              className="bg-primary text-primary-foreground hover:bg-primary/90 gap-2"
            >
              <PlusCircle className="h-4 w-4" />
              Add Entry
            </Button>
          </div>
        </CardContent>
      </Card>

      {/* Stats row */}
      <div className="grid grid-cols-3 gap-4">
        {[
          { label: 'Starting Weight', value: startingWeight != null ? `${startingWeight} kg` : '—' },
          { label: 'Current Weight', value: currentWeight != null ? `${currentWeight} kg` : '—' },
          { label: 'Total Change', value: renderChange() ?? '—' },
        ].map(({ label, value }) => (
          <Card key={label} className="bg-card border-border">
            <CardContent className="pt-4 pb-5">
              <p className="text-xs text-muted-foreground">{label}</p>
              <p className="text-2xl font-bold font-mono mt-1">{value}</p>
            </CardContent>
          </Card>
        ))}
      </div>

      {/* Weight chart */}
      <Card className="bg-card border-border">
        <CardHeader>
          <CardTitle className="text-base">Weight Over Time</CardTitle>
        </CardHeader>
        <CardContent>
          {chartData.length < 2 ? (
            <p className="text-sm text-muted-foreground py-8 text-center">
              Add at least 2 weight entries to see the chart.
            </p>
          ) : (
            <ResponsiveContainer width="100%" height={240}>
              <LineChart data={chartData} margin={{ top: 5, right: 10, left: -10, bottom: 5 }}>
                <CartesianGrid {...CHART_STYLE} stroke="#2a2a2a" />
                <XAxis
                  dataKey="date"
                  tick={{ fill: '#888', fontSize: 11 }}
                  axisLine={false}
                  tickLine={false}
                />
                <YAxis
                  tick={{ fill: '#888', fontSize: 11 }}
                  axisLine={false}
                  tickLine={false}
                  domain={['auto', 'auto']}
                />
                <Tooltip
                  contentStyle={{
                    background: '#1a1a1a',
                    border: '1px solid #2a2a2a',
                    borderRadius: '8px',
                    color: '#f5f5f5',
                    fontSize: 12,
                  }}
                  formatter={(v) => [`${v as number} kg`, 'Weight'] as [string, string]}
                />
                <Line
                  type="monotone"
                  dataKey="weight"
                  stroke="#c8f135"
                  strokeWidth={2}
                  dot={{ fill: '#c8f135', r: 3 }}
                  activeDot={{ r: 5 }}
                />
              </LineChart>
            </ResponsiveContainer>
          )}
        </CardContent>
      </Card>

      {/* Workouts per week chart */}
      {weeklyData.length > 0 && (
        <Card className="bg-card border-border">
          <CardHeader>
            <CardTitle className="text-base">Workouts per Week</CardTitle>
          </CardHeader>
          <CardContent>
            <ResponsiveContainer width="100%" height={200}>
              <BarChart data={weeklyData} margin={{ top: 5, right: 10, left: -10, bottom: 5 }}>
                <CartesianGrid {...CHART_STYLE} stroke="#2a2a2a" />
                <XAxis
                  dataKey="week"
                  tick={{ fill: '#888', fontSize: 11 }}
                  axisLine={false}
                  tickLine={false}
                />
                <YAxis
                  tick={{ fill: '#888', fontSize: 11 }}
                  axisLine={false}
                  tickLine={false}
                  allowDecimals={false}
                />
                <Tooltip
                  contentStyle={{
                    background: '#1a1a1a',
                    border: '1px solid #2a2a2a',
                    borderRadius: '8px',
                    color: '#f5f5f5',
                    fontSize: 12,
                  }}
                  formatter={(v) => [v as number, 'Workouts'] as [number, string]}
                />
                <Bar dataKey="count" fill="#c8f135" radius={[4, 4, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>
      )}
    </PageWrapper>
  );
}
