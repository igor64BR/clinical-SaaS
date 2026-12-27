import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { IonSpinner } from '@ionic/angular/ion-spinner';
import { TranslocoDirective } from '@jsverse/transloco';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { AuthFlowsService } from './auth.service';

/** Asks for a reset link. The answer is the same whether the e-mail has an account or not. */
@Component({
  selector: 'app-forgot-password',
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
            <h1 class="app-page__title">{{ t('auth.forgot.title') }}</h1>
            @if (sent()) {
              <div #feedback class="error" tabindex="-1">
                <app-alert-banner
                  tone="success"
                  [title]="t('auth.forgot.sentTitle')"
                  [body]="t('auth.forgot.sentText')"
                />
              </div>
              <a class="link" routerLink="/entrar">{{ t('auth.backToLogin') }}</a>
            } @else {
              <p class="app-page__lead">{{ t('auth.forgot.lead') }}</p>
              <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
                @if (errorKey(); as key) {
                  <div #feedback class="error" tabindex="-1">
                    <app-alert-banner tone="critical" [title]="t(key)" />
                  </div>
                }
                <app-text-field
                  [label]="t('login.email')"
                  [error]="invalid() ? t('login.emailRequired') : ''"
                >
                  <input
                    formControlName="email"
                    type="email"
                    inputmode="email"
                    autocomplete="username"
                  />
                </app-text-field>
                <ion-button type="submit" expand="block" [disabled]="busy()">
                  @if (busy()) {
                    <ion-spinner name="crescent" [attr.aria-label]="t('common.loading')" />
                  } @else {
                    {{ t('auth.forgot.submit') }}
                  }
                </ion-button>
                <a class="link" routerLink="/entrar">{{ t('auth.backToLogin') }}</a>
              </form>
            }
          </main>
        </div>
      </ion-content>
    </ng-container>
  `,
})
export class ForgotPasswordPage {
  private readonly auth = inject(AuthFlowsService);
  private readonly feedbackRef = viewChild<ElementRef<HTMLElement>>('feedback');

  readonly busy = signal(false);
  readonly sent = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
  });

  invalid(): boolean {
    const control = this.form.controls.email;
    return control.invalid && control.touched;
  }

  async submit(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.busy.set(true);
    this.errorKey.set(null);
    const result = await this.auth.forgot(this.form.getRawValue().email.trim());
    this.busy.set(false);
    if (result.ok || result.status === 400) {
      // 400 only for a malformed address the form already rejects: stay neutral anyway.
      this.sent.set(true);
    } else {
      this.errorKey.set(result.status === 429 ? 'auth.errors.tooMany' : 'auth.errors.failed');
    }
    setTimeout(() => this.feedbackRef()?.nativeElement.focus());
  }
}
