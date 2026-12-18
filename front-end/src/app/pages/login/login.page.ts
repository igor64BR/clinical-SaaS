import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { IonInput } from '@ionic/angular/ion-input';
import { IonInputPasswordToggle } from '@ionic/angular/ion-input-password-toggle';
import { AppFieldError } from '../../ui/field-error/field-error.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { IonSpinner } from '@ionic/angular/ion-spinner';
import { TranslocoDirective } from '@jsverse/transloco';
import { type LoginOutcome, SessionStore } from '../../core/session/session.store';

const ERROR_KEYS: Partial<Record<LoginOutcome, string>> = {
  'invalid-credentials': 'login.errors.invalid',
  'too-many-attempts': 'login.errors.tooMany',
  failed: 'login.errors.failed',
};

@Component({
  selector: 'app-login',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    TranslocoDirective,
    IonContent,
    IonInput,
    IonInputPasswordToggle,
    IonButton,
    AppFieldError,
    AppIcon,
    IonSpinner,
  ],
  styles: `
    .page {
      padding-top: var(--app-space-7);
    }
    h1 {
      font-size: var(--app-font-large-title);
    }
    form {
      display: grid;
      gap: var(--app-space-4);
    }
    .error {
      display: flex;
      gap: var(--app-space-2);
      padding: var(--app-space-3) var(--app-space-4);
      border: 1px solid var(--app-color-danger);
      border-radius: var(--app-radius-sm);
      color: var(--app-color-text);
    }
    .error app-icon {
      color: var(--app-color-danger);
    }
    .error:focus {
      outline: var(--app-focus-ring);
      outline-offset: 2px;
    }
    .note {
      color: var(--app-color-text-muted);
      font-size: var(--app-font-caption);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page app-page--narrow page">
          <h1 class="app-page__title">{{ t('login.title') }}</h1>
          <p class="app-page__lead">{{ t('login.subtitle') }}</p>
          <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
            @if (errorKey(); as key) {
              <div #error class="error" role="alert" tabindex="-1">
                <app-icon name="circle-alert" />
                <span>{{ t(key) }}</span>
              </div>
            }
            <div>
              <ion-input
                formControlName="email"
                type="email"
                inputmode="email"
                autocomplete="username"
                fill="outline"
                labelPlacement="floating"
                [label]="t('login.email')"
              />
              @if (invalid('email')) {
                <app-field-error [message]="t('login.emailRequired')" />
              }
            </div>
            <div>
              <ion-input
                formControlName="password"
                type="password"
                autocomplete="current-password"
                fill="outline"
                labelPlacement="floating"
                [label]="t('login.password')"
              >
                <ion-input-password-toggle slot="end" />
              </ion-input>
              @if (invalid('password')) {
                <app-field-error [message]="t('login.passwordRequired')" />
              }
            </div>
            <ion-button type="submit" expand="block" [disabled]="busy()">
              @if (busy()) {
                <ion-spinner name="crescent" [attr.aria-label]="t('common.loading')" />
              } @else {
                {{ t('login.submit') }}
              }
            </ion-button>
            <p class="note">{{ t('login.forgotSoon') }}</p>
          </form>
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class LoginPage {
  private readonly session = inject(SessionStore);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly errorRef = viewChild<ElementRef<HTMLElement>>('error');

  readonly busy = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  invalid(name: 'email' | 'password'): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
  }

  async submit(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.busy.set(true);
    this.errorKey.set(null);
    const { email, password } = this.form.getRawValue();
    const outcome = await this.session.login(email.trim(), password);
    this.busy.set(false);
    // Ionic keeps this page cached in the outlet stack; never leave the password in it.
    this.form.controls.password.reset();

    if (outcome === 'signed-in') {
      await this.router.navigateByUrl(this.route.snapshot.queryParamMap.get('returnUrl') ?? '/app');
      return;
    }

    if (outcome === 'choose-organization') {
      await this.router.navigate(['/organizacao']);
      return;
    }

    this.errorKey.set(ERROR_KEYS[outcome] ?? 'login.errors.failed');
    setTimeout(() => this.errorRef()?.nativeElement.focus());
  }
}
