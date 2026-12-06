import { ControllerPreview } from '../../../../../shared/components/controller-preview/controller-preview';
import { Component, input, output } from '@angular/core';
import { ControllerDesignDTO } from '../../../../../core/dtos/controllers/controller-design.dto';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'cb-design-editor',
  imports: [ControllerPreview, FormsModule],
  templateUrl: './design-editor.html',
})
export class DesignEditor {
  readonly draft = input.required<ControllerDesignDTO>({ alias: 'design' });
  readonly saving = input.required<boolean>();
  readonly error = input.required<string>();
  readonly saved = output<void>();

  protected submit(): void {
    if (!this.saving()) this.saved.emit();
  }
  readonly cancelled = output<void>();
}
