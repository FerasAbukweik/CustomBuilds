import { Component, input } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';

@Component({
  selector: 'cb-account-field',
  imports: [ReactiveFormsModule],
  templateUrl: './account-field.html',
})
export class AccountField {
  readonly label = input.required<string>();
  readonly name = input.required<string>();
  readonly control = input.required<FormControl<string>>();
  readonly invalid = input.required<boolean>();
  readonly pending = input.required<boolean>();
  readonly type = input('text');
  readonly placeholder = input('');
  readonly autocomplete = input<string>();
  readonly inputmode = input<string>();
  readonly minlength = input<string>();
  readonly maxlength = input<string>();
}
