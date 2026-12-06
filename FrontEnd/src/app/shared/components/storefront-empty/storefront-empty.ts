import { Component, inject, input } from '@angular/core';
import { PlatformService } from '../../../core/services/local/platform.service';

@Component({
  selector: 'cb-storefront-empty',
  template: `
    <section class="surface-frame mx-auto my-4 grid max-w-4xl sm:my-12 sm:grid-cols-[.9fr_1.1fr]">
      <img
        [src]="platform.data().media.editorial"
        alt=""
        class="h-40 w-full object-cover sm:h-full sm:min-h-72"
      />
      <div class="grid content-center justify-items-center gap-5 p-7 text-center sm:py-12">
        <h1 class="m-0 text-[clamp(1.65rem,3vw,2.5rem)]">{{ heading() }}</h1>
        @if (description(); as descriptionText) {
          <p class="max-w-[30ch] text-sm leading-relaxed text-muted">{{ descriptionText }}</p>
        }
        <div class="action-row justify-center"><ng-content /></div>
      </div>
    </section>
  `,
})
export class StorefrontEmpty {
  protected readonly platform = inject(PlatformService);
  readonly heading = input.required<string>();
  readonly description = input<string>();
}
