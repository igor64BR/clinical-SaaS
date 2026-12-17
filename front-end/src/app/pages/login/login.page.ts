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
import { IonNote } from '@ionic/angular/ion-note';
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
    IonNote,
    IonSpinner,
  ],
  styles: `
    .page {
      max-width: 400px;
      margin: 0 auto;
      padding: 48px 16px 24px;
    }
    h1 {
      margin: 0 0 4px;
      font-size: 1.75rem;
    }
    p.lead {
      margin: 0 0 24px;
      color: var(--ion-color-medium);
    }
    form {
      display: grid;
      gap: 16px;
    }
    .error {
      padding: 12px;
      border-radius: 8px;
      background: var(--ion-color-danger-tint);
      color: var(--ion-color-danger-contrast);
    }
    .error:focus {
      outline: 2px solid var(--ion-color-danger);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="page">
          <h1>{{ t('login.title') }}</h1>
          <p class="lead">{{ t('login.subtitle') }}</p>
          <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
            @if (errorKey(); as key) {
              <div #error class="error" role="alert" tabindex="-1">{{ t(key) }}</div>
            }
            <ion-input
              formControlName="email"
              type="email"
              inputmode="email"
              autocomplete="username"
              fill="outline"
              labelPlacement="stacked"
              [label]="t('login.email')"
              [errorText]="t('login.emailRequired')"
            />
            <ion-input
              formControlName="password"
              type="password"
              autocomplete="current-password"
              fill="outline"
              labelPlacement="stacked"
              [label]="t('login.password')"
              [errorText]="t('login.passwordRequired')"
            >
              <ion-input-password-toggle slot="end" />
            </ion-input>
            <ion-button type="submit" expand="block" [disabled]="busy()">
              @if (busy()) {
                <ion-spinner name="crescent" [attr.aria-label]="t('common.loading')" />
              } @else {
                {{ t('login.submit') }}
              }
            </ion-button>
            <ion-note>{{ t('login.forgotSoon') }}</ion-note>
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

    if (outcome === 'signed-in') {
      await this.router.navigateByUrl(this.route.snapshot.queryParamMap.get('returnUrl') ?? '/app');
      return;
    }

    if (outcome === 'choose-organization') {
      await this.router.navigate(['/organizacao']);
      return;
    }

    this.form.controls.password.reset();
    this.errorKey.set(ERROR_KEYS[outcome] ?? 'login.errors.failed');
    setTimeout(() => this.errorRef()?.nativeElement.focus());
  }
}
