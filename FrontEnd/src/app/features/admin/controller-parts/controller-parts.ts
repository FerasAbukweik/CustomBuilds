import { LoadingIndicator } from '../../../shared/components/loading-indicator/loading-indicator';
import { Visable } from '../../../shared/directives/visable/visable';
import { PartOptionEditor } from './components/part-option-editor/part-option-editor';
import { createPartOptionForm } from './components/part-option-editor/part-option-form';
import { ControllerBasePrice } from './components/controller-base-price/controller-base-price';
import { injectViewRequest } from '../../../core/utils/view-request';
import { finalize } from 'rxjs';
import { NotificationService } from '../../../core/services/local/notification.service';
import { CurrencyPipe } from '@angular/common';
import { Component, computed, effect, inject, linkedSignal, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Drawer } from '../../../shared/components/drawer/drawer';
import { thumbstickPartIndices } from '../../../core/utils/build-preview';
import { controllersByType } from '../../../core/data/controller-platforms';
import { ControllerType } from '../../../core/models/controller-type';
import type { PreviewView } from '../../../core/models/platform.types';
import { ControllerPreview } from '../../../shared/components/controller-preview/controller-preview';
import { SegmentedControl } from '../../../shared/components/segmented-control/segmented-control';
import type { PartInventoryDTO } from '../../../core/dtos/controllers/part-inventory.dto';
import type { PartOptionDTO } from '../../../core/dtos/controllers/part-option.dto';
import { ControllerPartsService } from '../../../core/services/data/controller-parts.service';

const views = [
  { id: 'top', label: 'Front' },
  { id: 'bottom', label: 'Rear' },
] as const;

@Component({
  selector: 'cb-controller-parts',
  imports: [
    LoadingIndicator,
    PartOptionEditor,
    ReactiveFormsModule,
    Drawer,
    ControllerBasePrice,
    ControllerPreview,
    CurrencyPipe,
    SegmentedControl,
    Visable,
  ],
  templateUrl: './controller-parts.html',
})
export class ControllerParts {
  private readonly observe = injectViewRequest();
  private readonly notifications = inject(NotificationService);
  private readonly service = inject(ControllerPartsService);
  protected readonly loadError = signal('');
  protected readonly saving = signal(false);
  protected readonly imageFile = signal<File | null | undefined>(undefined);
  private openedInventory: PartInventoryDTO | undefined;

  constructor() {
    effect((onCleanup) => {
      const sub = this.observe(
        this.service.loadStudio(this.platform(), []),
        'Could not load controller options.',
        this.loadError,
      );
      onCleanup(() => sub.unsubscribe());
    });
  }

  protected readonly platforms = Object.values(controllersByType).map(({ type, label }) => ({ id: type, label }));
  protected readonly views = views;
  protected readonly platform = signal(ControllerType.PS5);
  protected readonly data = computed(() => controllersByType[this.platform()]);
  protected readonly price = computed(() => this.service.prices()[this.data().id]);
  protected readonly parts = computed(() =>
    Object.values(this.service.inventory())
      .filter(({ key }) => key.startsWith(this.platform() + ':'))
      .sort((left, right) => left.displayOrder - right.displayOrder || left.key.localeCompare(right.key)),
  );
  protected readonly key = linkedSignal(() => this.platform() + ':Left thumbstick');
  protected readonly part = computed<PartInventoryDTO | undefined>(() =>
    this.parts().find(({ key }) => key === this.key()) ?? this.parts()[0],
  );
  protected readonly partName = computed(() => this.part()?.key.split(':').slice(1).join(':') ?? '');
  protected readonly view = linkedSignal<PreviewView>(() =>
    this.part()?.side === 'Rear' ? 'bottom' : 'top',
  );
  protected readonly query = signal('');
  protected readonly selectedId = signal<string | null>(null);
  protected readonly editor = signal<PartOptionDTO | 'new' | null>(null);
  protected readonly saveError = signal('');

  protected readonly optionPage = computed(() => this.service.optionPages()[this.part()?.key ?? '']);
  protected readonly canLoad = computed(() => this.service.studioPlatform() === this.platform()
    && !!this.part()
    && (!this.optionPage() || this.optionPage()!.loading || this.optionPage()!.remaining > 0));

  protected loadMore(): void {
    const part = this.part();
    if (!part) return;

    this.observe(this.service.loadOptions(part.key), 'Could not load options.', this.loadError);
  }

  protected readonly options = computed(() => this.part()?.options ?? []);
  protected readonly stock = computed(() =>
    this.options().reduce((total, option) => total + option.stock, 0),
  );
  protected readonly filtered = computed(() => {
    const query = this.query().trim().toLowerCase();
    return this.options().filter((option) => option.name.toLowerCase().includes(query));
  });
  protected readonly selected = computed(() =>
    this.options().find((option) => option.id === this.selectedId()),
  );
  protected readonly previewSelection = computed(() => {
    const data = this.data();
    const selection = data.parts.map(() => 0);
    const index = data.parts.findIndex(({ name }) => name === this.partName());
    if (index >= 0) selection[index] = this.selected()?.position ?? 0;
    const { base, left, right } = thumbstickPartIndices(data.parts);
    if (base >= 0 && (selection[left] || selection[right])) selection[base] = 1;

    return selection;
  });

  protected readonly form = createPartOptionForm(inject(FormBuilder));

  protected choosePart(key: string): void {
    this.key.set(key);
    this.selectedId.set(null);
    this.query.set('');
  }

  protected readonly addingPart = signal(false);
  protected readonly partError = signal('');
  protected readonly partForm = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(150)]],
    side: ['Front' as PartInventoryDTO['side']],
    displayOrder: [0, [Validators.required, Validators.min(0)]],
  });

  protected addPart(): void {
    this.partError.set('');
    this.partForm.reset({
      name: '',
      side: 'Front',
      displayOrder: (this.parts().at(-1)?.displayOrder ?? -1) + 1,
    });
    this.addingPart.set(true);
  }

  protected savePart(): void {
    const controller = this.price();
    const { name, side, displayOrder } = this.partForm.getRawValue();
    if (!controller || this.partForm.invalid || !name.trim() || this.saving()) return;

    this.saving.set(true);
    this.observe(
      this.service.createPart(controller.id, name.trim(), side, displayOrder).pipe(
        finalize(() => this.saving.set(false)),
      ),
      'Could not add the part.',
      this.partError,
      (part) => {
        this.addingPart.set(false);
        this.choosePart(part.key);
        this.notifications.show('Part added');
      },
    );
  }

  protected editOption(option?: PartOptionDTO): void {
    this.openedInventory = this.part();
    if (!this.openedInventory) return;

    this.saveError.set('');
    this.imageFile.set(undefined);
    this.form.reset({
      name: option?.name ?? '',
      price: option?.price ?? 0,
      stock: option?.stock ?? 0,
      thumbnail: option?.thumbnail ?? '',
      visible: option?.visible ?? true,
    });
    this.editor.set(option ?? 'new');
  }

  protected save(): void {
    const editing = this.editor();
    const inventory = this.openedInventory;
    if (!editing || !inventory || this.form.invalid || this.saving())
      return;

    this.saving.set(true);
    this.saveError.set('');

    this.editor.set(null);
    this.service
      .save(inventory, editing === 'new' ? null : editing.id, this.form.getRawValue(), this.imageFile())
      .pipe(
        finalize(() => {
          this.saving.set(false);
        }),
      )
      .subscribe({
        next: (saved) => {
          this.notifications.show(editing === 'new' ? 'Option added' : 'Option updated');
          if (this.part()?.key !== inventory.key) return;
          this.selectedId.set(editing === 'new' ? (saved.options.at(-1)?.id ?? null) : editing.id);
          this.query.set('');
          this.editor.set(null);
        },
        error: (error) => {
          if (this.part()?.key === inventory.key) this.editor.set(editing);
          this.saveError.set(this.notifications.showError(error, 'The option could not be saved.'));
        },
      });
  }
}
