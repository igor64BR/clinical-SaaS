import {
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  inject,
  OnInit,
  signal,
  viewChild,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { IonSpinner } from '@ionic/angular/ion-spinner';
import { TranslocoDirective } from '@jsverse/transloco';
import type { InvitationPreviewResponse } from '../../api/generated/types.gen';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { SessionStore } from '../../core/session/session.store';
import { AuthFlowsService } from './auth.service';
import { MIN_PASSWORD_LENGTH, matchingPasswords, takeToken } from './password-rules';

type State = 'loading' | 'ready' | 'invalid' | 'patient' | 'error' | 'done';

/**
 * Opened from the invitation e-mail (/aceitar-convite?token=). A new person also picks a name and a
 * password; someone who already has an account just confirms and signs in as usual.
 */
@Component({
  selector: 'app-accept-invitation',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    TranslocoDirective,
    IonContent,
    IonButton,
    IonSpinner,
    AppAlertBanner,
    AppSkeletonList,
    AppTextField,
  ],
  styleUrl: '../login/auth-page.scss',
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <div class="stage">
          <main class="app-page app-page--narrow page">
            <h1 class="app-page__title">{{ t('auth.invite.title') }}</h1>
            @switch (state()) {
              @case ('loading') {
                <app-skeleton-list [rows]="2" />
              }
              @case ('invalid') {
                <app-alert-banner
                  tone="critical"
                  [title]="t('auth.invite.invalidTitle')"
                  [body]="t('auth.invite.invalidText')"
                />
                <a class="link" routerLink="/entrar">{{ t('auth.backToLogin') }}</a>
              }
              @case ('patient') {
                <div #feedback class="error" tabindex="-1">
                  <app-alert-banner
                    tone="critical"
                    [title]="t('auth.invite.patientTitle')"
                    [body]="t('auth.invite.patientText')"
                  />
                </div>
                <a class="link" routerLink="/entrar">{{ t('auth.backToLogin') }}</a>
              }
              @case ('error') {
                <app-alert-banner tone="critical" [title]="t('auth.errors.failed')" />
                <ion-button expand="block" fill="outline" (click)="load()">
                  {{ t('common.retry') }}
                </ion-button>
              }
              @case ('done') {
                <div #feedback class="error" tabindex="-1">
                  <app-alert-banner
                    tone="success"
                    [title]="t('auth.invite.doneTitle')"
                    [body]="t(created() ? 'auth.invite.doneCreated' : 'auth.invite.doneExisting')"
                  />
                </div>
                <ion-button expand="block" routerLink="/entrar">{{ t('login.submit') }}</ion-button>
              }
              @default {
                @let p = preview()!;
                <p class="app-page__lead">{{ t('auth.invite.lead') }}</p>
                @if (signedIn()) {
                  <div class="session-warning">
                    <app-alert-banner
                      tone="warning"
                      [title]="t('auth.invite.sessionTitle')"
                      [body]="
                        signedInEmail()
                          ? t('auth.invite.sessionText', {
                              email: signedInEmail(),
                              invited: p.maskedEmail,
                            })
                          : t('auth.invite.sessionTextNoEmail', { invited: p.maskedEmail })
                      "
                    />
                    <ion-button
                      expand="block"
                      fill="outline"
                      [disabled]="signingOut()"
                      (click)="signOut()"
                    >
                      {{ t('auth.invite.signOut') }}
                    </ion-button>
                  </div>
                }
                <dl class="summary">
                  <dt>{{ t('auth.invite.organization') }}</dt>
                  <dd>{{ p.organizationName }}</dd>
                  <dt>{{ t('auth.invite.unit') }}</dt>
                  <dd>{{ p.unitName }}</dd>
                  <dt>{{ t('auth.invite.role') }}</dt>
                  <dd>{{ t('invitations.role.' + p.role) }}</dd>
                  <dt>{{ t('login.email') }}</dt>
                  <dd>{{ p.maskedEmail }}</dd>
                </dl>
                <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
                  @if (errorKey(); as key) {
                    <div #feedback class="error" tabindex="-1">
                      <app-alert-banner tone="critical" [title]="t(key)" />
                    </div>
                  }
                  @if (p.accountExists) {
                    <p class="note">{{ t('auth.invite.existingNote') }}</p>
                  } @else {
                    <app-text-field
                      [label]="t('auth.invite.name')"
                      [error]="nameInvalid() ? t('auth.errors.nameRequired') : ''"
                    >
                      <input
                        formControlName="name"
                        type="text"
                        autocomplete="name"
                        maxlength="200"
                      />
                    </app-text-field>
                    <app-text-field
                      [label]="t('auth.newPassword')"
                      [hint]="t('auth.passwordHint', { min: min })"
                      [error]="passwordError() ? t(passwordError()!, { min: min }) : ''"
                      [revealable]="true"
                      [revealLabel]="t('login.showPassword')"
                      [concealLabel]="t('login.hidePassword')"
                    >
                      <input
                        formControlName="password"
                        type="password"
                        autocomplete="new-password"
                      />
                    </app-text-field>
                    <app-text-field
                      [label]="t('auth.confirmPassword')"
                      [error]="mismatch() ? t('auth.errors.mismatch') : ''"
                      [revealable]="true"
                      [revealLabel]="t('login.showPassword')"
                      [concealLabel]="t('login.hidePassword')"
                    >
                      <input
                        formControlName="confirm"
                        type="password"
                        autocomplete="new-password"
                      />
                    </app-text-field>
                  }
                  <ion-button type="submit" expand="block" [disabled]="busy()">
                    @if (busy()) {
                      <ion-spinner name="crescent" [attr.aria-label]="t('common.loading')" />
                    } @else {
                      {{ t(p.accountExists ? 'auth.invite.accept' : 'auth.invite.create') }}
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
export class AcceptInvitationPage implements OnInit {
  private readonly auth = inject(AuthFlowsService);
  private readonly session = inject(SessionStore);
  private readonly feedbackRef = viewChild<ElementRef<HTMLElement>>('feedback');
  private readonly token = takeToken(inject(ActivatedRoute));

  readonly min = MIN_PASSWORD_LENGTH;
  readonly state = signal<State>('loading');
  readonly preview = signal<InvitationPreviewResponse | null>(null);
  readonly busy = signal(false);
  readonly created = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly signingOut = signal(false);
  /** A session from this device is active: the invitation may be for someone else. */
  readonly signedIn = computed(() => this.session.isAuthenticated());
  readonly signedInEmail = computed(() => this.session.context()?.user.email ?? null);
  readonly serverWeak = signal(false);
  readonly form = inject(NonNullableFormBuilder).group(
    {
      name: ['', [Validators.required, Validators.maxLength(200)]],
      password: ['', [Validators.required, Validators.minLength(MIN_PASSWORD_LENGTH)]],
      confirm: ['', Validators.required],
    },
    { validators: matchingPasswords },
  );

  ngOnInit(): void {
    void this.load();
  }

  /** Ends the current session and stays here, so the invited person can go on. */
  async signOut(): Promise<void> {
    this.signingOut.set(true);
    await this.session.logout();
    this.signingOut.set(false);
  }

  async load(): Promise<void> {
    if (!this.token) {
      this.state.set('invalid');
      return;
    }
    this.state.set('loading');
    if (!this.session.isAuthenticated()) await this.session.restore().catch(() => false);
    const result = await this.auth.preview(this.token);
    if (result.ok) {
      this.preview.set(result.data);
      if (result.data.accountExists) this.form.disable();
      this.state.set('ready');
    } else {
      this.state.set(result.status === 404 || result.status === 400 ? 'invalid' : 'error');
    }
  }

  nameInvalid(): boolean {
    const control = this.form.controls.name;
    return control.touched && control.invalid;
  }

  passwordError(): string | null {
    if (this.serverWeak()) return 'auth.errors.weak';
    const control = this.form.controls.password;
    return control.touched && control.invalid ? 'auth.errors.passwordShort' : null;
  }

  mismatch(): boolean {
    return this.form.controls.confirm.touched && this.form.hasError('mismatch');
  }

  async submit(): Promise<void> {
    this.serverWeak.set(false);
    const exists = this.preview()?.accountExists ?? false;
    if (!exists && this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.busy.set(true);
    this.errorKey.set(null);
    const { name, password } = this.form.getRawValue();
    const result = exists
      ? await this.auth.accept(this.token, null, null)
      : await this.auth.accept(this.token, name.trim(), password);
    this.busy.set(false);
    if (result.ok) {
      this.form.reset();
      this.created.set(result.data.accountCreated);
      this.state.set('done');
    } else if (result.status === 404 || (result.status === 400 && result.errors['token'])) {
      this.state.set('invalid');
    } else if (result.patientAccount) {
      this.state.set('patient');
    } else if (result.status === 400 && result.errors['password']) {
      this.serverWeak.set(true);
      this.form.controls.password.markAsTouched();
    } else {
      this.errorKey.set(result.status === 429 ? 'auth.errors.tooMany' : 'auth.errors.failed');
    }
    setTimeout(() => this.feedbackRef()?.nativeElement.focus());
  }
}
