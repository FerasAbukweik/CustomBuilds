import { NgTemplateOutlet } from '@angular/common';
import {
  afterRenderEffect,
  Component,
  ElementRef,
  input,
  output,
  viewChild,
  viewChildren,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import type { SegmentedOption } from './segmented-control.model';

function positionIndicator(
  indicator: HTMLElement,
  control: HTMLElement): void {
  indicator.style.width = `${control.offsetWidth}px`;
  indicator.style.height = `${control.offsetHeight}px`;
  indicator.style.transform = `translate(${control.offsetLeft}px, ${control.offsetTop}px)`;
}

@Component({
  selector: 'cb-segmented-control',
  imports: [NgTemplateOutlet, RouterLink],
  templateUrl: './segmented-control.html',
  styleUrl: './segmented-control.css',
  host: { class: 'block' },
})
export class SegmentedControl<Value extends string | number = string> {
  readonly options = input.required<readonly SegmentedOption<Value>[]>();
  readonly selected = input<Value | null>(null);
  readonly label = input<string>();
  readonly equalWidth = input(false);
  readonly compactOnMobile = input(false);
  readonly disabled = input(false);
  readonly optionSelected = output<SegmentedOption<Value>>();

  private readonly track = viewChild.required<ElementRef<HTMLElement>>('track');
  private readonly indicator = viewChild.required<ElementRef<HTMLElement>>('indicator');
  private readonly hover = viewChild.required<ElementRef<HTMLElement>>('hover');
  private readonly controls = viewChildren<ElementRef<HTMLElement>>('optionControl');

  constructor() {
    afterRenderEffect({
      read: (onCleanup) => {
        const track = this.track().nativeElement;
        const indicator = this.indicator().nativeElement;
        const controls = this.controls().map(({ nativeElement }) => nativeElement);
        const active = controls[this.options().findIndex(({ id }) => id === this.selected())];

        function update() {
          const ready = Boolean(active?.offsetWidth);
          if (ready) positionIndicator(indicator, active);

          track.classList.toggle('has-indicator', ready);
        }

        update();
        const observer = new ResizeObserver(update);
        observer.observe(track);
        controls.forEach((control) => observer.observe(control));
        onCleanup(() => observer.disconnect());
      },
    });
  }

  protected choose(
    option: SegmentedOption<Value>,
    event: MouseEvent): void {
    if (this.disabled()) return;
    if (
      option.route &&
      (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey)
    ) {
      return;
    }
    if (option.id !== this.selected()) this.optionSelected.emit(option);
  }

  protected hoverOption(
    event: PointerEvent,
    control: HTMLElement,
    option: SegmentedOption<Value>): void {
    const indicator = this.hover().nativeElement;
    if (this.disabled() || option.id === this.selected() || event.pointerType === 'touch') {
      this.clearHover();
      return;
    }

    positionIndicator(indicator, control);
    indicator.classList.add('visible-indicator');
  }

  protected clearHover(): void {
    this.hover().nativeElement.classList.remove('visible-indicator');
  }
}
