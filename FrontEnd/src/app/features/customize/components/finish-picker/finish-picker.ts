import { LoadingIndicator } from '../../../../shared/components/loading-indicator/loading-indicator';
import { Component, input, output, computed, signal, effect, inject } from '@angular/core';
import { BuildOption } from '../../../../core/models/build-option.types';
import { ControllerPartsService } from '../../../../core/services/data/controller-parts.service';
import { ControllerBuilderService } from '../../../../core/services/data/controller-builder.service';
import { injectViewRequest } from '../../../../core/utils/view-request';
import { Visable } from '../../../../shared/directives/visable/visable';
import { CurrencyPipe } from '@angular/common';
import { catchError, EMPTY, throwError } from 'rxjs';

@Component({
  selector: 'cb-finish-picker',
  imports: [LoadingIndicator, CurrencyPipe, Visable],
  styleUrl: './finish-picker.css',
  templateUrl: './finish-picker.html',
})
export class FinishPicker {
  readonly stage = input.required<number>();
  readonly position = input.required<number>();
  readonly picked = output<number>();
  private readonly inventory = inject(ControllerPartsService);
  private readonly builder = inject(ControllerBuilderService);
  private readonly observe = injectViewRequest();
  protected readonly optionError = signal('');
  protected readonly loadingParts = this.inventory.loading;
  private readonly currentPart = computed(() => this.builder.data().parts[this.stage()]);
  private readonly currentPartKey = computed(
    () => this.builder.data().id + ':' + this.currentPart().name,
  );
  protected readonly optionPage = computed(
    () => this.inventory.optionPages()[this.currentPartKey()],
  );
  protected readonly optionGroups = computed(() => {
    const finishes = (this.inventory.inventory()[this.currentPartKey()]?.options ?? [])
      .filter((option) => option.visible)
      .map(({ position }) => {
        const option = this.currentPart().options[position];
        return {
          option,
          index: position,
          available: this.builder.optionAvailable(this.stage(), position),
          solid: this.isSolidFinish(option),
        };
      });
    return [
      { label: 'Colors', finishes: finishes.filter(({ solid }) => solid) },
      { label: 'Styles', finishes: finishes.filter(({ solid }) => !solid) },
    ].filter(({ finishes }) => finishes.length);
  });

  protected readonly hasMoreOptions = computed(() => {
    const page = this.optionPage();
    return (
      this.inventory.studioPlatform() === this.builder.data().id &&
      !!this.inventory.inventory()[this.currentPartKey()] &&
      (!page || page.loading || page.remaining > 0)
    );
  });

  constructor() {
    effect(() => {
      this.currentPartKey();
      this.inventory.studioPlatform();
      this.optionError.set('');
    });
  }

  protected loadMoreOptions(): void {
    const key = this.currentPartKey();
    this.observe(
      this.inventory
        .loadOptions(key)
        .pipe(
          catchError((error: unknown) =>
            key === this.currentPartKey() ? throwError(() => error) : EMPTY,
          ),
        ),
      'Could not load modifications.',
      this.optionError,
    );
  }

  private isSolidFinish(option: BuildOption): boolean {
    if (this.currentPart().name === 'Front shell' && option.name === 'Standard') return true;

    return /^(?:(?:standard|shadow) )?(?:black|white|gr[ae]y|red|green|blue|orange|yellow|pink|purple|brown|beige|silver|gold)(?: (?:matte?|glossy))?$/i.test(
      option.name,
    );
  }
}
