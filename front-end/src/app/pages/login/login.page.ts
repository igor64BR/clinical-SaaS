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
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppField } from '../../ui/field/field.component';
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
    AppAlertBanner,
    AppField,
    IonSpinner,
  ],
  styles: `
    .page {
      padding-top: var(--app-space-7);
    }
    form {
      display: grid;
      gap: var(--app-space-4);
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
              <div #error class="error" tabindex="-1">
                <app-alert-banner tone="critical" [title]="t(key)" />
              </div>
            }
            <app-field
              [label]="t('login.email')"
              [error]="invalid('email') ? t('login.emailRequired') : ''"
            >
              <ion-input
                formControlName="email"
                type="email"
                inputmode="email"
                autocomplete="username"
              />
            </app-field>
            <app-field
              [label]="t('login.password')"
              [error]="invalid('password') ? t('login.passwordRequired') : ''"
            >
              <ion-input formControlName="password" type="password" autocomplete="current-password">
                <ion-input-password-toggle slot="end" />
              </ion-input>
            </app-field>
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
