import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { IonSpinner } from '@ionic/angular/ion-spinner';
import { TranslocoDirective } from '@jsverse/transloco';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { AuthFlowsService } from './auth.service';
import { MIN_PASSWORD_LENGTH, matchingPasswords } from './password-rules';

type State = 'form' | 'done' | 'invalid';

/** Opened from the e-mail link (/redefinir-senha?token=). Single use, 30 minutes. */
@Component({
  selector: 'app-reset-password',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    TranslocoDirective,
    IonContent,
    IonButton,
    IonSpinner,
    AppAlertBanner,
    AppTextField,
  ],
  styleUrl: '../login/auth-page.scss',
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <div class="stage">
          <main class="app-page app-page--narrow page">
            <h1 class="app-page__title">{{ t('auth.reset.title') }}</h1>
            @switch (state()) {
              @case ('done') {
                <div #feedback class="error" tabindex="-1">
                  <app-alert-banner
                    tone="success"
                    [title]="t('auth.reset.doneTitle')"
                    [body]="t('auth.reset.doneText')"
                  />
                </div>
                <ion-button expand="block" routerLink="/entrar">{{ t('login.submit') }}</ion-button>
              }
              @case ('invalid') {
                <div #feedback class="error" tabindex="-1">
                  <app-alert-banner
                    tone="critical"
                    [title]="t('auth.reset.invalidTitle')"
                    [body]="t('auth.reset.invalidText')"
                  />
                </div>
                <ion-button expand="block" routerLink="/esqueci-senha">
                  {{ t('auth.reset.askAgain') }}
                </ion-button>
              }
              @default {
                <p class="app-page__lead">{{ t('auth.reset.lead', { min: min }) }}</p>
                <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
                  @if (errorKey(); as key) {
                    <div #feedback class="error" tabindex="-1">
                      <app-alert-banner tone="critical" [title]="t(key)" />
                    </div>
                  }
                  <app-text-field
                    [label]="t('auth.newPassword')"
                    [hint]="t('auth.passwordHint', { min: min })"
                    [error]="passwordError() ? t(passwordError()!, { min: min }) : ''"
                    [revealable]="true"
                    [revealLabel]="t('login.showPassword')"
                    [concealLabel]="t('login.hidePassword')"
                  >
                    <input formControlName="password" type="password" autocomplete="new-password" />
                  </app-text-field>
                  <app-text-field
                    [label]="t('auth.confirmPassword')"
                    [error]="mismatch() ? t('auth.errors.mismatch') : ''"
                    [revealable]="true"
                    [revealLabel]="t('login.showPassword')"
                    [concealLabel]="t('login.hidePassword')"
                  >
                    <input formControlName="confirm" type="password" autocomplete="new-password" />
                  </app-text-field>
                  <ion-button type="submit" expand="block" [disabled]="busy()">
                    @if (busy()) {
                      <ion-spinner name="crescent" [attr.aria-label]="t('common.loading')" />
                    } @else {
                      {{ t('auth.reset.submit') }}
                    }
                  </ion-button>
                </form>
              }
            }
          </main>
        </div>
      </ion-content>
    </ng-container>
  `,
})
export class ResetPasswordPage {
  private readonly auth = inject(AuthFlowsService);
  private readonly feedbackRef = viewChild<ElementRef<HTMLElement>>('feedback');
  private readonly token = inject(ActivatedRoute).snapshot.queryParamMap.get('token') ?? '';

  readonly min = MIN_PASSWORD_LENGTH;
  readonly busy = signal(false);
  readonly state = signal<State>(this.token ? 'form' : 'invalid');
  readonly errorKey = signal<string | null>(null);
  /** Rejected by the server policy (e.g. a password too common). */
  readonly serverWeak = signal(false);
  readonly form = inject(NonNullableFormBuilder).group(
    {
      password: ['', [Validators.required, Validators.minLength(MIN_PASSWORD_LENGTH)]],
      confirm: ['', Validators.required],
    },
    { validators: matchingPasswords },
  );

  passwordError(): string | null {
    const control = this.form.controls.password;
    if (this.serverWeak()) return 'auth.errors.weak';
    if (!control.touched || control.valid) return null;
    return 'auth.errors.passwordShort';
  }

  mismatch(): boolean {
    return this.form.controls.confirm.touched && this.form.hasError('mismatch');
  }

  async submit(): Promise<void> {
    this.serverWeak.set(false);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.busy.set(true);
    this.errorKey.set(null);
    const result = await this.auth.reset(this.token, this.form.getRawValue().password);
    this.busy.set(false);
    this.form.reset();
    if (result.ok) {
      this.state.set('done');
    } else if (result.status === 400 && result.errors['newPassword']) {
      this.serverWeak.set(true);
      this.form.markAllAsTouched();
    } else if (result.status === 400) {
      this.state.set('invalid');
    } else {
      this.errorKey.set(result.status === 429 ? 'auth.errors.tooMany' : 'auth.errors.failed');
    }
    setTimeout(() => this.feedbackRef()?.nativeElement.focus());
  }
}
