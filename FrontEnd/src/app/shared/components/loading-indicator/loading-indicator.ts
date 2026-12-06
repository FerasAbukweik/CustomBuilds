import { Component, input } from '@angular/core';

@Component({
  selector: 'cb-loading-indicator',
  host: { class: 'block', role: 'status' },
  template: `
    <div
      class="flex items-center justify-center gap-2.5 rounded-2xl px-3 py-3 text-sm font-medium text-muted"
      [class.min-h-28]="!compact()"
      [class.bg-surface-raised]="!compact()"
      [class.border]="!compact()"
      [class.border-divider]="!compact()"
    >
      <span
        class="size-[18px] shrink-0 rounded-full border-2 border-graphite/20 border-t-accent-strong motion-safe:animate-spin"
        aria-hidden="true"
      ></span>
      <span>{{ label() }}</span>
    </div>
  `,
})
export class LoadingIndicator {
  readonly label = input.required<string>();
  readonly compact = input(false);
}
