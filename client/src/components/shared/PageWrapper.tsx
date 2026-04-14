import type { ReactNode } from 'react';

interface PageWrapperProps {
  title: string;
  children: ReactNode;
  action?: ReactNode;
}

export function PageWrapper({ title, children, action }: PageWrapperProps) {
  return (
    <div className="flex-1 space-y-6 p-6 md:p-8">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold tracking-tight text-foreground">{title}</h1>
        {action && <div>{action}</div>}
      </div>
      {children}
    </div>
  );
}
