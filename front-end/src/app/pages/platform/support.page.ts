import {
  ChangeDetectionStrategy,
  Component,
  OnDestroy,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { Router } from '@angular/router';
import type { ViewWillEnter, ViewWillLeave } from '@ionic/angular';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type { SupportOrganizationResponse } from '../../api/generated/types.gen';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { formatCnpj, isValidReason, REASON_MAX, REASON_MIN } from './platform-rules';
import { PlatformService } from './platform.service';

/**
 * W-SUP-07 / W-SUP-08: support access to registry data (units and team). The result lives only in
 * this page's memory: leaving the screen discards it and coming back asks for a new reason (D-96).
 */
@Component({
  selector: 'app-support-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    IonContent,
    IonButton,
    AppAlertBanner,
    AppInnerHeader,
    AppStatusBadge,
    AppTextField,
  ],
  styleUrl: './support.page.scss',
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page app-page--detail">
          <app-inner-header
            [title]="t('platform.support.title')"
            [backLink]="'/app/organizacoes/' + id()"
          />
          @if (data(); as support) {
            <app-alert-banner
              tone="info"
              [title]="t('platform.support.banner')"
              [body]="t('platform.support.bannerReason', { reason: reasonUsed() })"
            />
            <p class="org">
              <strong>{{ support.organization.name }}</strong>
              @if (support.organization.cnpj) {
                · <span class="tabular">{{ cnpj() }}</span>
              }
            </p>

            <section class="card" aria-labelledby="support-units">
              <h2 id="support-units" class="card__title">{{ t('platform.support.units') }}</h2>
              @if (support.units.length === 0) {
                <p class="muted">{{ t('platform.support.noUnits') }}</p>
              } @else {
                <ul class="list">
                  @for (unit of support.units; track unit.id) {
                    <li class="list__item">
                      <span>{{ unit.name }}</span>
                      <app-status-badge
                        [tone]="unit.isActive ? 'success' : 'neutral'"
                        [label]="
                          t(
                            unit.isActive
                              ? 'platform.support.unitActive'
                              : 'platform.support.unitInactive'
                          )
                        "
                      />
                    </li>
                  }
                </ul>
              }
            </section>

            <section class="card" aria-labelledby="support-team">
              <h2 id="support-team" class="card__title">{{ t('platform.support.team') }}</h2>
              @if (support.team.length === 0) {
                <p class="muted">{{ t('platform.support.noTeam') }}</p>
              } @else {
                <ul class="list">
                  @for (member of support.team; track member.userId + member.unitId) {
                    <li class="list__item list__item--stack">
                      <span class="strong">{{ member.fullName }}</span>
                      <span class="muted">{{ member.email }}</span>
                      <span class="muted"
                        >{{ t('roles.' + member.role) }} · {{ unitName(member.unitId) }}</span
                      >
                    </li>
                  }
                </ul>
              }
            </section>

            <p class="muted">{{ t('platform.support.discardNote') }}</p>
            <ion-button fill="outline" (click)="close()">{{
              t('platform.support.close')
            }}</ion-button>
          } @else {
            <p class="app-page__lead">{{ t('platform.support.lead') }}</p>
            @if (failed()) {
              <app-alert-banner tone="critical" [title]="t('platform.support.failed')" />
            }
            <form (submit)="$event.preventDefault(); open()" novalidate>
              <app-text-field
                [label]="t('platform.support.reason')"
                [required]="true"
                [requiredLabel]="t('platform.required')"
                [hint]="t('platform.support.reasonHint', { min: min })"
                [error]="
                  showShort() ? t('platform.reason.tooShort', { missing: missing(), min: min }) : ''
                "
              >
                <textarea
                  rows="3"
                  [attr.maxlength]="max"
                  [value]="reason()"
                  (input)="reason.set($any($event.target).value)"
                  (blur)="touched.set(true)"
                ></textarea>
              </app-text-field>
              <ion-button type="submit" [disabled]="!valid() || busy()">{{
                busy() ? t('platform.support.opening') : t('platform.support.open')
              }}</ion-button>
            </form>
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class SupportPage implements ViewWillEnter, ViewWillLeave, OnDestroy {
  /** Route param. */
  readonly id = input.required<string>();

  private readonly platform = inject(PlatformService);
  private readonly router = inject(Router);
  private readonly transloco = inject(TranslocoService);

  protected readonly min = REASON_MIN;
  protected readonly max = REASON_MAX;
  readonly reason = signal('');
  readonly touched = signal(false);
  readonly busy = signal(false);
  readonly failed = signal(false);
  /** In memory only. Never copied to storage, a service or the router state. */
  readonly data = signal<SupportOrganizationResponse | null>(null);
  readonly reasonUsed = signal('');

  readonly valid = computed(() => isValidReason(this.reason()));
  readonly missing = computed(() => Math.max(0, REASON_MIN - this.reason().trim().length));
  readonly showShort = computed(() => this.touched() && !this.valid() && this.reason() !== '');
  readonly cnpj = computed(() => formatCnpj(this.data()?.organization.cnpj ?? ''));

  ionViewWillEnter(): void {
    this.discard();
  }

  ionViewWillLeave(): void {
    this.discard();
  }

  ngOnDestroy(): void {
    this.discard();
  }

  unitName(unitId: string): string {
    return (
      this.data()?.units.find((unit) => unit.id === unitId)?.name ??
      this.transloco.translate('platform.noValue')
    );
  }

  async open(): Promise<void> {
    if (!this.valid() || this.busy()) return;
    this.busy.set(true);
    this.failed.set(false);
    const reason = this.reason().trim();
    const result = await this.platform.openSupport(this.id(), reason);
    this.busy.set(false);
    if (result.ok) {
      this.reasonUsed.set(reason);
      this.data.set(result.data);
      return;
    }
    if (result.status === 403) void this.router.navigate(['/app/sem-permissao']);
    else this.failed.set(true);
  }

  /** Ends the access: forgets everything and goes back to the organization. */
  close(): void {
    this.discard();
    void this.router.navigate(['/app/organizacoes', this.id()]);
  }

  private discard(): void {
    this.data.set(null);
    this.reasonUsed.set('');
    this.reason.set('');
    this.touched.set(false);
    this.failed.set(false);
  }
}
