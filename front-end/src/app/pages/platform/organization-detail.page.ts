import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import type { ViewWillEnter } from '@ionic/angular';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { IonModal } from '@ionic/angular/ion-modal';
import { ToastController } from '@ionic/angular/toast-controller';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type { PlatformOrganizationItem } from '../../api/generated/types.gen';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { formatDateTime } from '../medical-records/medical-records-rules';
import { formatCnpj } from './platform-rules';
import { PlatformService } from './platform.service';
import { ReasonDialog, type ReasonDialogError } from './reason-dialog.component';

export type StatusAction = 'suspend' | 'reactivate';

/** W-SUP-03 / W-SUP-05 / W-SUP-04: organization detail with suspend and reactivate. Registry data only. */
@Component({
  selector: 'app-organization-detail-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    IonContent,
    IonButton,
    IonModal,
    AppAlertBanner,
    AppErrorState,
    AppInnerHeader,
    AppSkeletonList,
    AppStatusBadge,
    ReasonDialog,
  ],
  styleUrl: './organization-detail.page.scss',
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page app-page--detail">
          @if (org(); as org) {
            <app-inner-header [title]="org.name" backLink="/app/organizacoes" />
            @if (org.status === 'suspended') {
              <app-alert-banner
                tone="warning"
                [title]="t('platform.organization.suspendedBanner', { date: suspendedAt() })"
                [body]="t('platform.organization.suspendedBannerBody')"
              />
            }
            <div class="status">
              <app-status-badge
                [tone]="org.status === 'suspended' ? 'warning' : 'success'"
                [label]="t('platform.status.' + org.status)"
              />
            </div>

            <section class="card" [attr.aria-label]="t('platform.organization.data')">
              <h2 class="card__title">{{ t('platform.organization.data') }}</h2>
              <dl class="facts">
                @for (fact of facts(); track fact.key) {
                  <div class="fact">
                    <dt>{{ t('platform.organization.fields.' + fact.key) }}</dt>
                    <dd>{{ fact.value }}</dd>
                  </div>
                }
              </dl>
            </section>

            <div
              class="actions"
              role="group"
              [attr.aria-label]="t('platform.organization.actions.label')"
            >
              @if (org.status === 'suspended') {
                <ion-button (click)="openDialog('reactivate')">{{
                  t('platform.organization.actions.reactivate')
                }}</ion-button>
              } @else {
                <ion-button fill="outline" class="destructive" (click)="openDialog('suspend')">{{
                  t('platform.organization.actions.suspend')
                }}</ion-button>
              }
              <ion-button fill="outline" [routerLink]="['/app/organizacoes', org.id, 'suporte']">{{
                t('platform.organization.actions.support')
              }}</ion-button>
              <ion-button
                fill="outline"
                routerLink="/app/auditoria-plataforma"
                [queryParams]="{ organizationId: org.id }"
                >{{ t('platform.organization.actions.audit') }}</ion-button
              >
            </div>
          } @else if (notFound()) {
            <app-inner-header
              [title]="t('platform.organization.title')"
              backLink="/app/organizacoes"
            />
            <app-error-state
              [title]="t('platform.organization.notFound')"
              [description]="''"
              [retryable]="false"
            />
          } @else if (failed()) {
            <app-inner-header
              [title]="t('platform.organization.title')"
              backLink="/app/organizacoes"
            />
            <app-error-state [title]="t('platform.organization.loadFailed')" (retry)="load()" />
          } @else {
            <app-inner-header
              [title]="t('platform.organization.title')"
              backLink="/app/organizacoes"
            />
            <app-skeleton-list [rows]="5" />
          }
        </main>
      </ion-content>

      <ion-modal class="sheet-modal" [isOpen]="dialog() !== null" (didDismiss)="closeDialog()">
        <ng-template>
          @if (dialog(); as action) {
            <app-reason-dialog
              [title]="t('platform.reason.' + action + '.title', { name: org()?.name ?? '' })"
              [consequence]="t('platform.reason.' + action + '.consequence')"
              [label]="t('platform.reason.label')"
              [hint]="t('platform.reason.hint', { min: 10 })"
              [confirmLabel]="t('platform.reason.' + action + '.confirm')"
              [destructive]="action === 'suspend'"
              [busy]="dialogBusy()"
              [error]="dialogError()"
              (confirmed)="confirm(action, $event)"
              (cancelled)="closeDialog()"
            />
          }
        </ng-template>
      </ion-modal>
    </ng-container>
  `,
})
export class OrganizationDetailPage implements ViewWillEnter {
  /** Route param. */
  readonly id = input.required<string>();

  private readonly platform = inject(PlatformService);
  private readonly router = inject(Router);
  private readonly toasts = inject(ToastController);
  private readonly transloco = inject(TranslocoService);

  readonly org = signal<PlatformOrganizationItem | null>(null);
  readonly failed = signal(false);
  readonly notFound = signal(false);
  readonly dialog = signal<StatusAction | null>(null);
  readonly dialogBusy = signal(false);
  readonly dialogError = signal<ReasonDialogError>(null);

  readonly suspendedAt = computed(() => {
    const at = this.org()?.suspendedAt;
    return at ? formatDateTime(at) : '';
  });

  readonly facts = computed(() => {
    const org = this.org();
    if (!org) return [];
    const none = this.transloco.translate('platform.noValue');
    const t = (key: string) => this.transloco.translate(key);
    return [
      { key: 'legalName', value: org.legalName },
      { key: 'name', value: org.name },
      { key: 'cnpj', value: org.cnpj ? formatCnpj(org.cnpj) : none },
      { key: 'slug', value: org.slug },
      { key: 'status', value: t(`platform.status.${org.status}`) },
      { key: 'createdAt', value: formatDateTime(org.createdAt) },
      ...(org.suspendedAt ? [{ key: 'suspendedAt', value: this.suspendedAt() }] : []),
      { key: 'units', value: String(Number(org.unitCount)) },
      { key: 'users', value: String(Number(org.userCount)) },
    ];
  });

  ionViewWillEnter(): void {
    void this.load();
  }

  async load(): Promise<void> {
    this.failed.set(false);
    this.notFound.set(false);
    const result = await this.platform.getOrganization(this.id());
    if (result.ok) {
      this.org.set(result.data);
      return;
    }
    if (result.status === 403) void this.router.navigate(['/app/sem-permissao']);
    this.org.set(null);
    if (result.status === 404) this.notFound.set(true);
    else this.failed.set(true);
  }

  openDialog(action: StatusAction): void {
    this.dialogError.set(null);
    this.dialog.set(action);
  }

  closeDialog(): void {
    this.dialog.set(null);
    this.dialogError.set(null);
    this.dialogBusy.set(false);
  }

  async confirm(action: StatusAction, reason: string): Promise<void> {
    if (this.dialogBusy()) return;
    this.dialogBusy.set(true);
    this.dialogError.set(null);
    const id = this.id();
    const result =
      action === 'suspend'
        ? await this.platform.suspend(id, reason)
        : await this.platform.reactivate(id, reason);
    this.dialogBusy.set(false);
    if (result.ok) {
      this.closeDialog();
      await this.load();
      await this.toast(
        action === 'suspend'
          ? 'platform.organization.suspended'
          : 'platform.organization.reactivated',
      );
      return;
    }
    if (result.status === 403) {
      this.closeDialog();
      void this.router.navigate(['/app/sem-permissao']);
      return;
    }
    if (result.status === 409) {
      this.dialogError.set('stale');
      await this.load();
      return;
    }
    this.dialogError.set(result.status === 400 ? 'invalid' : 'failed');
  }

  private async toast(key: string): Promise<void> {
    const toast = await this.toasts.create({
      message: this.transloco.translate(key),
      duration: 2500,
      position: 'bottom',
    });
    await toast.present();
  }
}
