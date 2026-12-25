import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Injector,
  inject,
  signal,
} from '@angular/core';
import {
  type AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import type { CreatedOrganizationResponse } from '../../api/generated/types.gen';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppMask } from '../../ui/mask/mask.directive';
import { focusAfterRender } from '../../ui/tabs/focus-after-render';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { formatDateTime } from '../medical-records/medical-records-rules';
import { isValidCnpj, isValidSlug, slugify } from './platform-rules';
import { PlatformService } from './platform.service';

type Field = 'legalName' | 'name' | 'cnpj' | 'slug' | 'adminEmail';
const FIELDS: readonly Field[] = ['legalName', 'name', 'cnpj', 'slug', 'adminEmail'];
const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
const cnpjRule = (control: AbstractControl) =>
  !control.value || isValidCnpj(control.value) ? null : { cnpj: true };
const slugRule = (control: AbstractControl) =>
  !control.value || isValidSlug(control.value) ? null : { slug: true };

/** W-SUP-02 / D-SUP-02: create an organization and invite its first admin. */
@Component({
  selector: 'app-organization-form-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    TranslocoDirective,
    IonContent,
    IonButton,
    AppAlertBanner,
    AppIcon,
    AppInnerHeader,
    AppMask,
    AppTextField,
  ],
  styleUrl: './organization-form.page.scss',
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page app-page--form">
          @if (created(); as org) {
            <app-inner-header
              [title]="t('platform.newOrg.done.title')"
              backLink="/app/organizacoes"
            />
            <section class="done" aria-live="polite">
              <app-icon name="check" [size]="24" />
              <h2>{{ org.name }}</h2>
              <p>
                {{
                  t('platform.newOrg.done.message', { email: org.adminEmail, date: expiresAt() })
                }}
              </p>
              <div class="actions">
                <ion-button [routerLink]="['/app/organizacoes', org.id]">{{
                  t('platform.newOrg.done.openOrganization')
                }}</ion-button>
                <ion-button fill="outline" routerLink="/app/organizacoes">{{
                  t('platform.newOrg.done.backToList')
                }}</ion-button>
              </div>
            </section>
          } @else {
            <app-inner-header [title]="t('platform.newOrg.title')" backLink="/app/organizacoes" />
            <p class="app-page__lead">{{ t('platform.newOrg.lead') }}</p>
            @if (failed()) {
              <app-alert-banner tone="critical" [title]="t('platform.newOrg.failed')" />
            }
            <form [formGroup]="form" (ngSubmit)="save()" novalidate>
              <app-text-field
                [label]="t('platform.newOrg.fields.legalName')"
                [required]="true"
                [requiredLabel]="t('platform.required')"
                [error]="invalid('legalName') ? t(errorKey('legalName')) : ''"
              >
                <input formControlName="legalName" autocomplete="off" />
              </app-text-field>
              <app-text-field
                [label]="t('platform.newOrg.fields.name')"
                [hint]="t('platform.newOrg.hints.name')"
                [error]="invalid('name') ? t(errorKey('name')) : ''"
              >
                <input formControlName="name" autocomplete="off" />
              </app-text-field>
              <div class="row">
                <app-text-field
                  [label]="t('platform.newOrg.fields.cnpj')"
                  [required]="true"
                  [requiredLabel]="t('platform.required')"
                  [error]="invalid('cnpj') ? t(errorKey('cnpj')) : ''"
                >
                  <input formControlName="cnpj" appMask="cnpj" />
                </app-text-field>
                <app-text-field
                  [label]="t('platform.newOrg.fields.slug')"
                  [hint]="t('platform.newOrg.hints.slug')"
                  [required]="true"
                  [requiredLabel]="t('platform.required')"
                  [error]="invalid('slug') ? t(errorKey('slug')) : ''"
                >
                  <input
                    formControlName="slug"
                    autocomplete="off"
                    autocapitalize="none"
                    spellcheck="false"
                    (input)="slugEdited = true"
                  />
                </app-text-field>
              </div>
              <app-text-field
                [label]="t('platform.newOrg.fields.adminEmail')"
                [hint]="t('platform.newOrg.hints.adminEmail')"
                [required]="true"
                [requiredLabel]="t('platform.required')"
                [error]="invalid('adminEmail') ? t(errorKey('adminEmail')) : ''"
              >
                <input formControlName="adminEmail" type="email" autocomplete="off" />
              </app-text-field>
              <div class="actions">
                <ion-button type="submit" [disabled]="busy()">{{
                  t('platform.newOrg.submit')
                }}</ion-button>
                <ion-button fill="outline" routerLink="/app/organizacoes">{{
                  t('common.cancel')
                }}</ion-button>
              </div>
            </form>
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class OrganizationFormPage {
  private readonly platform = inject(PlatformService);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef, { optional: true });

  readonly busy = signal(false);
  readonly failed = signal(false);
  readonly created = signal<CreatedOrganizationResponse | null>(null);
  /** True once the user typed in the slug: from then on the name no longer rewrites it. */
  slugEdited = false;

  readonly form = inject(NonNullableFormBuilder).group({
    legalName: ['', [Validators.required, Validators.maxLength(200)]],
    name: ['', Validators.maxLength(200)],
    cnpj: ['', [Validators.required, cnpjRule]],
    slug: ['', [Validators.required, slugRule]],
    adminEmail: ['', [Validators.required, Validators.pattern(EMAIL), Validators.maxLength(320)]],
  });

  constructor() {
    const suggest = () => {
      if (this.slugEdited) return;
      const { name, legalName } = this.form.getRawValue();
      this.form.controls.slug.setValue(slugify(name.trim() || legalName), { emitEvent: false });
    };
    this.form.controls.legalName.valueChanges.subscribe(suggest);
    this.form.controls.name.valueChanges.subscribe(suggest);
  }

  expiresAt(): string {
    const org = this.created();
    return org ? formatDateTime(org.inviteExpiresAt) : '';
  }

  invalid(field: Field): boolean {
    const control = this.form.controls[field];
    return control.invalid && control.touched;
  }

  /** i18n key of the first error: server error wins, then the client validators. */
  errorKey(field: Field): string {
    const errors = this.form.controls[field].errors;
    if (errors?.['server']) return errors['server'] as string;
    if (errors?.['required']) return 'platform.newOrg.errors.required';
    if (errors?.['maxlength']) return 'platform.newOrg.errors.tooLong';
    return `platform.newOrg.errors.${field}`;
  }

  async save(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.focusFirstError();
      return;
    }
    this.busy.set(true);
    this.failed.set(false);
    const v = this.form.getRawValue();
    const result = await this.platform.createOrganization({
      legalName: v.legalName.trim(),
      name: v.name.trim() || null,
      cnpj: v.cnpj,
      slug: v.slug.trim(),
      adminEmail: v.adminEmail.trim(),
    });
    if (result.ok) {
      this.busy.set(false);
      this.created.set(result.data);
      return;
    }
    if (result.status === 403) {
      this.busy.set(false);
      void this.router.navigate(['/app/sem-permissao']);
      return;
    }
    if (result.status === 409) await this.showConflict(v.cnpj);
    else if (!(result.status === 400 && this.applyServerErrors(result.errors))) {
      this.failed.set(true);
    }
    this.busy.set(false);
    this.focusFirstError();
  }

  /** The API answers 409 for CNPJ and slug alike; looking the CNPJ up tells which field to blame. */
  private async showConflict(cnpj: string): Promise<void> {
    const digits = cnpj.replace(/\D/g, '');
    const found = await this.platform.listOrganizations({ search: digits, page: 1 });
    const cnpjTaken = found.ok && found.data.items.some((org) => org.cnpj === digits);
    const field = cnpjTaken ? this.form.controls.cnpj : this.form.controls.slug;
    field.setErrors({
      server: cnpjTaken ? 'platform.newOrg.errors.cnpjInUse' : 'platform.newOrg.errors.slugInUse',
    });
    field.markAsTouched();
  }

  private applyServerErrors(errors: Record<string, string[]>): boolean {
    let matched = false;
    for (const key of Object.keys(errors)) {
      const field = key[0].toLowerCase() + key.slice(1);
      if (!FIELDS.includes(field as Field)) continue;
      const control = this.form.controls[field as Field];
      control.setErrors({ server: `platform.newOrg.errors.${field}` });
      control.markAsTouched();
      matched = true;
    }
    return matched;
  }

  private focusFirstError(): void {
    const first = FIELDS.find((field) => this.invalid(field));
    if (first) {
      focusAfterRender(this.host?.nativeElement, `[formcontrolname="${first}"]`, this.injector);
    }
  }
}
