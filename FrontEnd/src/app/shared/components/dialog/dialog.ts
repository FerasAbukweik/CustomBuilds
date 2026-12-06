import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  input,
  output,
  viewChild,
} from '@angular/core';

@Component({
  selector: 'cb-dialog',
  templateUrl: './dialog.html',
})
export class Dialog {
  readonly label = input.required<string>();
  readonly showHeading = input(false);
  readonly wide = input(false);
  readonly placement = input<'center' | 'end'>('center');
  readonly padded = input(true);
  protected readonly surfaceClasses = computed(() =>
    this.placement() === 'end'
      ? 'fixed inset-y-0 inset-e-0 inset-s-auto m-0 h-dvh max-h-none w-full max-w-[38rem] border-s bg-canvas-light shadow-card-glass backdrop:bg-scrim/40'
      : 'm-auto max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] rounded-panel border-4 bg-navigation-surface shadow-panel frosted-glass backdrop:bg-scrim/40 backdrop:backdrop-blur-sm ' +
        (this.wide() ? 'max-w-[66rem]' : 'max-w-md'),
  );
  readonly closed = output<void>();
  private readonly surface = viewChild.required<ElementRef<HTMLDialogElement>>('surface');

  constructor() {
    afterNextRender(() => this.surface().nativeElement.showModal());
  }

  protected onSurfaceClick(event: MouseEvent): void {
    if (event.target === this.surface().nativeElement) this.close();
  }

  close(): void {
    this.surface().nativeElement.close();
  }
}
