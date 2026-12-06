import { AccountField } from './components/account-field/account-field';
import { finalize } from 'rxjs';
import { CurrencyPipe } from '@angular/common';
import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators,
  type AbstractControl,
  type ValidationErrors,
} from '@angular/forms';

import { NotificationService } from '../../../../../core/services/local/notification.service';
import { AuthError, AuthService } from '../../../../../core/services/data/auth.service';
import { SegmentedControl } from '../../../segmented-control/segmented-control';
import type { SegmentedOption } from '../../../segmented-control/segmented-control.model';

type AuthMode = 'login' | 'register';

const fieldLabels = {
  identifier: 'Email or phone number',
  username: 'Username',
  email: 'Email',
  phone: 'Phone number',
  password: 'Password',
} as const;

type AuthField = keyof typeof fieldLabels;

function nonBlank({ value }: AbstractControl): ValidationErrors | null {
  return value.trim() ? null : { required: true };
}

function phoneNumber({ value }: AbstractControl): ValidationErrors | null {
  const phone = value.trim();
  const digitCount = phone.replace(/\D/g, '').length;

  return !phone || (/^\+?[0-9(). -]+$/.test(phone) && digitCount >= 7 && digitCount <= 15)
    ? null
    : { phone: true };
}

function loginIdentifier(control: AbstractControl): ValidationErrors | null {
  if (!control.value.trim()) return null;

  const issue = control.value.includes('@') ? Validators.email(control) : phoneNumber(control);

  return issue ? { identifier: true } : null;
}

@Component({
  selector: 'cb-account-form',
  imports: [AccountField, CurrencyPipe, SegmentedControl, ReactiveFormsModule],
  templateUrl: './account-form.html',
})
export class AccountForm {
  private readonly auth = inject(AuthService);
  private readonly injector = inject(Injector);
  private readonly notifications = inject(NotificationService);
  private readonly errorMessages = viewChild<ElementRef<HTMLElement>>('errorMessages');
  private readonly builder = inject(FormBuilder).nonNullable;

  readonly checkout = input<{ itemCount: number; subtotal: number }>();
  readonly dialogLabel = input.required<string>();
  readonly dismissed = output<void>();
  readonly authenticated = output<void>();
  protected readonly modes: readonly SegmentedOption<AuthMode>[] = [
    { id: 'login', label: 'Log in' },
    { id: 'register', label: 'Sign up' },
  ];
  protected readonly mode = signal<AuthMode>('login');
  protected readonly register = computed(() => this.mode() === 'register');
  protected readonly pending = signal(false);

  protected readonly loginForm = this.builder.group({
    identifier: ['', [nonBlank, loginIdentifier]],
    password: ['', Validators.required],
  });
  protected readonly signupForm = this.builder.group({
    username: ['', nonBlank],
    email: ['', [nonBlank, Validators.email]],
    phone: ['', [nonBlank, phoneNumber]],
    password: ['', [Validators.required, Validators.minLength(8)]],
  });

  protected readonly form = computed(() => (this.register() ? this.signupForm : this.loginForm));
  private readonly requestError = signal('');
  private readonly submitted = signal(false);
  private readonly activeFields = computed<readonly AuthField[]>(() =>
    this.register() ? ['username', 'email', 'phone', 'password'] : ['identifier', 'password'],
  );

  protected issues(): string[] {
    const issues = this.activeFields()
      .filter((field) => this.submitted() || this.isInvalid(field))
      .map((field) => this.fieldMessage(field))
      .filter(Boolean);
    if (this.form().hasError('credentials')) {
      issues.push('Email, phone number, or password is incorrect.');
    }
    if (this.requestError()) issues.push(this.requestError());

    return issues;
  }

  protected isInvalid(field: AuthField): boolean {
    const control = this.controlFor(field);
    return !!control?.touched && control.dirty && control.invalid;
  }

  protected setMode(mode: AuthMode): void {
    this.mode.set(mode);
    this.submitted.set(false);
    this.requestError.set('');
  }

  protected submit(): void {
    if (this.pending()) return;

    const form = this.form();
    this.requestError.set('');
    this.submitted.set(true);
    if (form.invalid) {
      this.revealErrors();
      return;
    }

    this.pending.set(true);

    const { identifier, password } = this.loginForm.getRawValue();
    const request = this.register()
      ? this.auth.register(this.signupForm.getRawValue())
      : this.auth.login(identifier, password);
    request.pipe(finalize(() => this.pending.set(false))).subscribe({
      next: () => {
        this.authenticated.emit();
      },
      error: (error) => {
        this.notifications.showError(
          error,
          error instanceof Error ? error.message : 'Unable to continue. Please try again.',
        );
        if (error instanceof AuthError) {
          switch (error.reason) {
            case 'credentials':
              this.loginForm.setErrors({ credentials: true });
              break;
            case 'emailTaken':
              this.signupForm.controls.email.setErrors({ duplicate: error.message });
              break;
            case 'phoneTaken':
              this.signupForm.controls.phone.setErrors({ duplicate: error.message });
              break;
          }
        } else {
          this.requestError.set(
            error instanceof Error ? error.message : 'Unable to continue. Please try again.',
          );
        }

        this.revealErrors();
      },
    });
  }

  private revealErrors(): void {
    afterNextRender(
      () => this.errorMessages()?.nativeElement.scrollIntoView({ block: 'nearest' }),
      { injector: this.injector },
    );
  }

  private controlFor(field: AuthField) {
    return this.register() ? this.signupForm.get(field) : this.loginForm.get(field);
  }

  private fieldMessage(field: AuthField): string {
    const control = this.controlFor(field);
    if (!control?.invalid) return '';
    if (control.hasError('required')) return fieldLabels[field] + ' is required.';
    if (control.hasError('email')) return 'Enter a valid email address.';
    if (control.hasError('phone')) return 'Enter a valid phone number (7–15 digits).';
    if (control.hasError('identifier')) return 'Enter a valid email address or phone number.';
    if (control.hasError('minlength')) return 'Use at least 8 characters for the password.';

    return control.getError('duplicate') ?? '';
  }
}
