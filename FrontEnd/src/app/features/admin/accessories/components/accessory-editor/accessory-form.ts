import { FormBuilder, Validators } from '@angular/forms';
import { ControllerType } from '../../../../../core/models/controller-type';

const productImage = /^https:\/\/[^\s]+$/i;
const money = /^\d+(?:\.\d{1,2})?$/;
export function createAccessoryForm(forms: FormBuilder) {
  return forms.nonNullable.group({
    platform: forms.nonNullable.control<ControllerType | ''>('', Validators.required),
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)]],
    category: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(50)]],
    price: [0, [Validators.required, Validators.min(0), Validators.pattern(money)]],
    image: ['', [Validators.pattern(productImage), Validators.maxLength(2048)]],
    description: ['', Validators.maxLength(500)],
  });
}
