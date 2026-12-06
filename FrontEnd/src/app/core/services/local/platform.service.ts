import { Injectable, computed, signal } from '@angular/core';
import { controllersByType } from '../../data/controller-platforms';
import { ControllerType } from '../../models/controller-type';

const storageKey = 'cb.platform';

function readControllerType(): ControllerType {
  try {
    const stored = localStorage.getItem(storageKey);
    if (stored === 'xbox' || stored === String(ControllerType.Xbox)) {
      return ControllerType.Xbox;
    }
  } catch {
    // Use the default when the browser blocks storage.
  }

  return ControllerType.PS5;
}

@Injectable({ providedIn: 'root' })
export class PlatformService {
  private readonly selected = signal(readControllerType());
  readonly controllerType = this.selected.asReadonly();
  readonly data = computed(() => controllersByType[this.selected()]);

  select(type: ControllerType): void {
    this.selected.set(type);

    try {
      localStorage.setItem(storageKey, String(type));
    } catch {
      // The selection is still active on this page.
    }
  }
}
