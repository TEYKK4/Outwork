import { useEffect } from 'react';
import { useRouteError } from 'react-router-dom';
import { Button } from '@/components/ui/button';

const RELOAD_FLAG = 'outwork:chunk-reload';

function isChunkLoadError(error: unknown): boolean {
  return (
    error instanceof Error &&
    /dynamically imported module|Importing a module script failed|error loading dynamically imported module/i.test(
      error.message,
    )
  );
}

function readFlag(): boolean {
  try {
    return sessionStorage.getItem(RELOAD_FLAG) === '1';
  } catch {
    return false;
  }
}

function writeFlag(value: boolean) {
  try {
    if (value) sessionStorage.setItem(RELOAD_FLAG, '1');
    else sessionStorage.removeItem(RELOAD_FLAG);
  } catch {
    // storage unavailable — reload guard just won't persist
  }
}

// Shown when a route throws. After a redeploy, old chunk hashes 404 —
// reload once to pick up the new build instead of showing an error.
export function RouteError() {
  const error = useRouteError();
  const shouldReload = isChunkLoadError(error) && !readFlag();

  useEffect(() => {
    if (shouldReload) {
      writeFlag(true);
      window.location.reload();
    } else {
      writeFlag(false);
    }
  }, [shouldReload]);

  if (shouldReload) return null;

  return (
    <div className="flex min-h-screen flex-col items-center justify-center gap-4 bg-background p-6 text-center">
      <h1 className="text-xl font-semibold">Something went wrong</h1>
      <p className="text-sm text-muted-foreground">Please reload the page and try again.</p>
      <Button onClick={() => window.location.reload()}>Reload</Button>
    </div>
  );
}
