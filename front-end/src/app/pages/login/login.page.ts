import { safeReturnUrl } from '../../core/navigation/safe-return-url';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppTextField } from '../../ui/text-field/text-field.component';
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
    RouterLink,
    TranslocoDirective,
    IonContent,
    IonButton,
    AppAlertBanner,
    AppTextField,
    IonSpinner,
  ],
  styleUrl: './auth-page.scss',
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <div class="stage">
          <main class="app-page app-page--narrow page">
            <h1 class="app-page__title">{{ t('login.title') }}</h1>
            <p class="app-page__lead">{{ t('login.subtitle') }}</p>
            <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
              @if (errorKey(); as key) {
                <div #error class="error" tabindex="-1">
                  <app-alert-banner tone="critical" [title]="t(key)" />
                </div>
              }
              <app-text-field
                [label]="t('login.email')"
                [error]="invalid('email') ? t('login.emailRequired') : ''"
              >
                <input
                  formControlName="email"
                  type="email"
                  inputmode="email"
                  autocomplete="username"
                />
              </app-text-field>
              <app-text-field
                [label]="t('login.password')"
                [error]="invalid('password') ? t('login.passwordRequired') : ''"
                [revealable]="true"
                [revealLabel]="t('login.showPassword')"
                [concealLabel]="t('login.hidePassword')"
              >
                <input formControlName="password" type="password" autocomplete="current-password" />
              </app-text-field>
              <ion-button type="submit" expand="block" [disabled]="busy()">
                @if (busy()) {
                  <ion-spinner name="crescent" [attr.aria-label]="t('common.loading')" />
                } @else {
                  {{ t('login.submit') }}
                }
              </ion-button>
              <a class="link" routerLink="/esqueci-senha">{{ t('login.forgot') }}</a>
            </form>
          </main>
        </div>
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
      await this.router.navigateByUrl(
        safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl')),
      );
      return;
    }

    if (outcome === 'choose-organization') {
      const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
      await this.router.navigate(['/organizacao'], returnUrl ? { queryParams: { returnUrl } } : {});
      return;
    }

    this.errorKey.set(ERROR_KEYS[outcome] ?? 'login.errors.failed');
    setTimeout(() => this.errorRef()?.nativeElement.focus());
  }
}
