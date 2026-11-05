import { useState } from 'react';
import { Loader2 } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Checkbox } from '@/components/ui/checkbox';
import { Slider } from '@/components/ui/slider';
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/ui/select';
import { FITNESS_GOALS, FITNESS_LEVELS, EQUIPMENT_OPTIONS } from '@/lib/constants';
import type { WizardData } from '@/types/plan';
import type { EquipmentType } from '@/types/profile';

interface PlannerWizardProps {
  defaultValues: WizardData;
  onGenerate: (data: WizardData) => void;
  isGenerating: boolean;
}

export function PlannerWizard({ defaultValues, onGenerate, isGenerating }: PlannerWizardProps) {
  const [form, setForm] = useState<WizardData>(() => defaultValues);

  function toggleEquipment(value: EquipmentType) {
    setForm((prev) => ({
      ...prev,
      equipmentOverride: prev.equipmentOverride.includes(value)
        ? prev.equipmentOverride.filter((e) => e !== value)
        : [...prev.equipmentOverride, value],
    }));
  }

  return (
    <div className="max-w-2xl space-y-8">
      {/* Stable preferences */}
      <div className="space-y-6">
        <div>
          <h2 className="text-sm font-semibold text-muted-foreground uppercase tracking-wide mb-4">
            Your Session
          </h2>
          <div className="space-y-4">
            <div className="space-y-2">
              <Label>Fitness Goal</Label>
              <Select
                value={form.goal}
                onValueChange={(v) =>
                  setForm((prev) => ({ ...prev, goal: v as WizardData['goal'] }))
                }
                disabled={isGenerating}
              >
                <SelectTrigger>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  {FITNESS_GOALS.map((g) => (
                    <SelectItem key={g.value} value={g.value}>
                      {g.label}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>

            <div className="space-y-2">
              <Label>Fitness Level</Label>
              <Select
                value={form.level}
                onValueChange={(v) =>
                  setForm((prev) => ({ ...prev, level: v as WizardData['level'] }))
                }
                disabled={isGenerating}
              >
                <SelectTrigger>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  {FITNESS_LEVELS.map((l) => (
                    <SelectItem key={l.value} value={l.value}>
                      {l.label}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>

            <div className="space-y-3">
              <Label>
                Days per Week —{' '}
                <span className="text-primary font-semibold">{form.workoutsPerWeek}</span>
              </Label>
              <Slider
                value={[form.workoutsPerWeek]}
                onValueChange={(vals) =>
                  setForm((prev) => ({
                    ...prev,
                    workoutsPerWeek: Array.isArray(vals) ? vals[0] : vals,
                  }))
                }
                min={1}
                max={7}
                step={1}
                disabled={isGenerating}
                className="w-full"
              />
              <div className="flex justify-between text-xs text-muted-foreground">
                <span>1</span>
                <span>7</span>
              </div>
            </div>
          </div>
        </div>

        {/* Ephemeral overrides */}
        <div>
          <h2 className="text-sm font-semibold text-muted-foreground uppercase tracking-wide mb-4">
            Today's Overrides
          </h2>
          <div className="space-y-4">
            <div className="space-y-2">
              <Label>Available Equipment</Label>
              <div className="grid grid-cols-2 gap-2 pt-1">
                {EQUIPMENT_OPTIONS.map((eq) => (
                  <label key={eq.value} className="flex items-center gap-2 cursor-pointer">
                    <Checkbox
                      checked={form.equipmentOverride.includes(eq.value as EquipmentType)}
                      onCheckedChange={() => toggleEquipment(eq.value as EquipmentType)}
                      disabled={isGenerating}
                    />
                    <span className="text-sm">{eq.label}</span>
                  </label>
                ))}
              </div>
            </div>

            <div className="space-y-2">
              <Label>Session Notes</Label>
              <Textarea
                value={form.sessionNotes}
                onChange={(e) => setForm((prev) => ({ ...prev, sessionNotes: e.target.value }))}
                placeholder="e.g., avoid legs today, only 45 min"
                maxLength={1000}
                className="resize-none"
                disabled={isGenerating}
              />
            </div>
          </div>
        </div>
      </div>

      <Button
        onClick={() => onGenerate(form)}
        disabled={isGenerating}
        className="w-full"
        size="lg"
      >
        {isGenerating ? (
          <>
            <Loader2 className="h-4 w-4 animate-spin mr-2" />
            Generating your plan…
          </>
        ) : (
          'Generate My Plan'
        )}
      </Button>
    </div>
  );
}
