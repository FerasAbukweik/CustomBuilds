import { FormBuilder, Validators } from '@angular/forms';

export function createPartOptionForm(forms: FormBuilder) {
  return forms.nonNullable.group({
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)]],
    price: [0, [Validators.required, Validators.min(0)]],
    stock: [0, [Validators.required, Validators.min(0), Validators.pattern(/^\d+$/)]],
    thumbnail: ['', Validators.pattern(/^https:\/\/[^\s]+$/i)],
    visible: [true],
  });
}
