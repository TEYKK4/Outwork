import { Sparkles } from 'lucide-react';
import { Button } from '@/components/ui/button';
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetTrigger,
} from '@/components/ui/sheet';
import { ChatThread } from './ChatThread';
import type { ChatMessage } from './usePlanner';

interface RefineDrawerProps {
  messages: ChatMessage[];
  isGenerating: boolean;
  onSend: (message: string) => void;
}

export function RefineDrawer({ messages, isGenerating, onSend }: RefineDrawerProps) {
  return (
    <Sheet>
      <SheetTrigger
        render={<Button variant="outline" className="fixed bottom-6 right-6 z-40 gap-2 shadow-lg" />}
      >
        <Sparkles className="h-4 w-4" />
        Refine with AI
      </SheetTrigger>
      <SheetContent side="right" className="w-[480px] sm:max-w-[480px] p-0 flex flex-col">
        <SheetHeader className="px-4 py-3 border-b border-border">
          <SheetTitle>Refine with AI</SheetTitle>
        </SheetHeader>
        <div className="flex-1 min-h-0">
          <ChatThread messages={messages} isGenerating={isGenerating} onSend={onSend} />
        </div>
      </SheetContent>
    </Sheet>
  );
}
