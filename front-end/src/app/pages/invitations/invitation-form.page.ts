import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { IonSpinner } from '@ionic/angular/ion-spinner';
import { TranslocoDirective } from '@jsverse/transloco';
import type { UnitResponse } from '../../api/generated/types.gen';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { INVITATION_ROLES, type InvitationRole } from './invitation-rules';
import { InvitationsService } from './invitations.service';

type Field = 'email' | 'role' | 'unitId';

/** New team invitation: e-mail, role and unit. The link goes by e-mail and lasts 7 days. */
@Component({
  selector: 'app-invitation-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    TranslocoDirective,
    IonContent,
    IonButton,
    IonSpinner,
    AppAlertBanner,
    AppInnerHeader,
    AppTextField,
  ],
  styles: `
    form {
      display: grid;
      gap: var(--app-space-4);
    }
    .lead {
      margin: 0 0 var(--app-space-4);
      color: var(--app-color-text-muted);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page app-page--form">
          <app-inner-header [title]="t('invitations.form.title')" backLink="/app/convites" />
          <p class="lead">{{ t('invitations.form.lead') }}</p>
          <form [formGroup]="form" (ngSubmit)="save()" novalidate>
            @if (errorKey(); as key) {
              <app-alert-banner tone="critical" [title]="t(key)" />
            }
            <app-text-field
              [label]="t('login.email')"
              [required]="true"
              [requiredLabel]="t('units.required')"
              [error]="invalid('email') ? t('login.emailRequired') : ''"
            >
              <input formControlName="email" type="email" inputmode="email" autocomplete="off" />
            </app-text-field>
            <app-text-field
              [label]="t('invitations.form.role')"
              [required]="true"
              [requiredLabel]="t('units.required')"
              [error]="invalid('role') ? t('invitations.form.roleRequired') : ''"
            >
              <select formControlName="role">
                <option value=""></option>
                @for (role of roles; track role) {
                  <option [value]="role">{{ t('invitations.role.' + role) }}</option>
                }
              </select>
            </app-text-field>
            <app-text-field
              [label]="t('invitations.form.unit')"
              [required]="true"
              [requiredLabel]="t('units.required')"
              [error]="invalid('unitId') ? t('invitations.form.unitRequired') : ''"
            >
              <select formControlName="unitId">
                <option value=""></option>
                @for (unit of units(); track unit.id) {
                  <option [value]="unit.id">{{ unit.name }}</option>
                }
              </select>
            </app-text-field>
            <ion-button type="submit" [disabled]="busy()">
              @if (busy()) {
                <ion-spinner name="crescent" [attr.aria-label]="t('common.loading')" />
              } @else {
                {{ t('invitations.form.submit') }}
              }
            </ion-button>
          </form>
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class InvitationFormPage implements OnInit {
  private readonly invitations = inject(InvitationsService);
  private readonly router = inject(Router);

  readonly roles = INVITATION_ROLES;
  readonly units = signal<UnitResponse[]>([]);
  readonly busy = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    role: ['', Validators.required],
    unitId: ['', Validators.required],
  });

  async ngOnInit(): Promise<void> {
    const result = await this.invitations.activeUnits();
    if (!result.ok) return;
    this.units.set(result.data);
    if (result.data.length === 1) this.form.controls.unitId.setValue(result.data[0].id);
  }

  invalid(name: Field): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
  }

  async save(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.busy.set(true);
    this.errorKey.set(null);
    const { email, role, unitId } = this.form.getRawValue();
    const result = await this.invitations.create(email.trim(), role as InvitationRole, unitId);
    this.busy.set(false);
    if (result.ok) {
      this.form.reset();
      await this.router.navigate(['/app/convites', result.data.id], {
        state: { created: true },
      });
      return;
    }
    if (result.status === 409) this.errorKey.set('invitations.form.duplicate');
    else if (result.status === 400 && result.errors['email'])
      this.form.controls.email.setErrors({ email: true });
    else this.errorKey.set('invitations.form.failed');
  }
}
