import { afterNextRender, DestroyRef, Directive, ElementRef, inject, output } from '@angular/core';

@Directive({ selector: '[visable]' })
export class Visable {
  readonly visable = output<void>();

  constructor() {
    const element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const destroy = inject(DestroyRef);

    afterNextRender(() => {
      const observer = new IntersectionObserver((entries) => {
        for (const entry of entries) {
          if (entry.isIntersecting) this.visable.emit();
        }
      });

      observer.observe(element);
      destroy.onDestroy(() => observer.disconnect());
    });
  }
}
