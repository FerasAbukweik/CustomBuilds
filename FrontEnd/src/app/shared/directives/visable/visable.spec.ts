import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { afterEach, vi } from 'vitest';
import { Visable } from './visable';

@Component({
  imports: [Visable],
  template: '<div visable (visable)="appearances.update(increment)"></div>',
})
class Host {
  readonly appearances = signal(0);
  readonly increment = (value: number) => value + 1;
}

afterEach(() => vi.unstubAllGlobals());

it('keeps observing the same element through repeated visibility changes', async () => {
  let receive!: IntersectionObserverCallback;
  const observe = vi.fn();
  const disconnect = vi.fn();

  vi.stubGlobal('IntersectionObserver', class {
    constructor(callback: IntersectionObserverCallback) {
      receive = callback;
    }

    observe = observe;
    disconnect = disconnect;
  });

  const fixture = TestBed.createComponent(Host);
  fixture.detectChanges();
  await fixture.whenStable();

  const element = fixture.nativeElement.firstElementChild;
  expect(observe).toHaveBeenCalledExactlyOnceWith(element);

  const emit = (isIntersecting: boolean) =>
    receive([{ isIntersecting } as IntersectionObserverEntry], {} as IntersectionObserver);

  emit(true);
  emit(false);
  emit(true);
  expect(fixture.componentInstance.appearances()).toBe(2);
  expect(disconnect).not.toHaveBeenCalled();

  fixture.destroy();
  expect(disconnect).toHaveBeenCalledOnce();
});
