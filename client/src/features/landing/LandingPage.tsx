import { Link } from 'react-router-dom';
import { Dumbbell, Sparkles, BarChart2, ShieldCheck, ChevronRight } from 'lucide-react';
import { buttonVariants } from '@/components/ui/button';
import { cn } from '@/lib/utils';

const FEATURES = [
  {
    icon: Sparkles,
    title: 'AI-Generated Workouts',
    description:
      'Describe your goals and constraints in plain language. Claude builds a personalised plan in seconds.',
  },
  {
    icon: BarChart2,
    title: 'Progress Tracking',
    description:
      'Log weight, track streaks, and visualise your trajectory with clear charts over time.',
  },
  {
    icon: ShieldCheck,
    title: 'Health-Aware Planning',
    description:
      'Injuries, equipment limits, busy schedules — the AI adapts every workout to your reality.',
  },
];

export function LandingPage() {
  return (
    <div className="flex min-h-screen flex-col bg-background text-foreground">

      {/* ── Nav ── */}
      <header className="sticky top-0 z-50 border-b border-border bg-background/80 backdrop-blur">
        <div className="mx-auto flex h-14 max-w-5xl items-center justify-between px-4">
          <div className="flex items-center gap-2">
            <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary">
              <Dumbbell className="h-4 w-4 text-primary-foreground" />
            </div>
            <span className="font-bold tracking-tight">Outwork</span>
          </div>
          <nav className="flex items-center gap-2">
            <Link to="/login" className={buttonVariants({ variant: 'ghost', size: 'sm' })}>
              Sign in
            </Link>
            <Link
              to="/register"
              className={cn(
                buttonVariants({ size: 'sm' }),
                'bg-primary text-primary-foreground hover:bg-primary/90 font-semibold',
              )}
            >
              Get started
            </Link>
          </nav>
        </div>
      </header>

      {/* ── Hero ── */}
      <section className="flex flex-1 flex-col items-center justify-center px-4 py-24 text-center">
        <div className="inline-flex items-center gap-2 rounded-full border border-border bg-card px-3 py-1 text-xs text-muted-foreground mb-6">
          <Sparkles className="h-3 w-3 text-primary" />
          Powered by Claude AI
        </div>

        <h1 className="max-w-2xl text-4xl font-extrabold leading-tight tracking-tight sm:text-5xl md:text-6xl">
          Your personal trainer,{' '}
          <span className="text-primary">built by AI</span>
        </h1>

        <p className="mt-5 max-w-xl text-base text-muted-foreground sm:text-lg">
          Outwork creates smart, adaptive workout plans tailored to your goals,
          equipment, and health — and gets better every time you give feedback.
        </p>

        <div className="mt-8 flex flex-wrap items-center justify-center gap-3">
          <Link
            to="/register"
            className={cn(
              buttonVariants({ size: 'lg' }),
              'bg-primary text-primary-foreground hover:bg-primary/90 font-semibold gap-2 h-11 px-6',
            )}
          >
            Start for free <ChevronRight className="h-4 w-4" />
          </Link>
          <Link
            to="/login"
            className={cn(buttonVariants({ variant: 'outline', size: 'lg' }), 'h-11 px-6')}
          >
            Sign in
          </Link>
        </div>
      </section>

      {/* ── Features ── */}
      <section className="border-t border-border bg-card/40 px-4 py-20">
        <div className="mx-auto max-w-5xl">
          <p className="mb-12 text-center text-sm font-medium uppercase tracking-widest text-muted-foreground">
            Why Outwork
          </p>
          <div className="grid gap-6 sm:grid-cols-3">
            {FEATURES.map(({ icon: Icon, title, description }) => (
              <div key={title} className="rounded-xl border border-border bg-card p-6 space-y-3">
                <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/10">
                  <Icon className="h-5 w-5 text-primary" />
                </div>
                <h3 className="font-semibold">{title}</h3>
                <p className="text-sm text-muted-foreground leading-relaxed">{description}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* ── CTA ── */}
      <section className="border-t border-border px-4 py-20 text-center">
        <h2 className="text-2xl font-bold sm:text-3xl">Ready to outwork yourself?</h2>
        <p className="mt-3 text-muted-foreground">Free to start. No credit card required.</p>
        <Link
          to="/register"
          className={cn(
            buttonVariants({ size: 'lg' }),
            'mt-6 bg-primary text-primary-foreground hover:bg-primary/90 font-semibold h-11 px-8',
          )}
        >
          Create your account
        </Link>
      </section>

      {/* ── Footer ── */}
      <footer className="border-t border-border px-4 py-6">
        <div className="mx-auto flex max-w-5xl items-center justify-between text-xs text-muted-foreground">
          <div className="flex items-center gap-2">
            <div className="flex h-5 w-5 items-center justify-center rounded bg-primary">
              <Dumbbell className="h-3 w-3 text-primary-foreground" />
            </div>
            Outwork
          </div>
          <span>AI-powered fitness planning</span>
        </div>
      </footer>
    </div>
  );
}
