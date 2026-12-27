import { ChangeDetectionStrategy, Component, inject, input, OnInit, signal } from '@angular/core';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type { InvitationResponse } from '../../api/generated/types.gen';
import { AppActionBar } from '../../ui/action-bar/action-bar.component';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import type { StatusTone } from '../../ui/status-tone';
import { InvitationCard } from './invitation-card.component';
import { InvitationsService } from './invitations.service';

interface Message {
  tone: StatusTone;
  key: string;
}

/** One invitation: resend (new link, new 7 days) or revoke while it is pending. */
@Component({
  selector: 'app-invitation-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    IonContent,
    IonButton,
    AppActionBar,
    AppAlertBanner,
    AppInnerHeader,
    AppSkeletonList,
    InvitationCard,
  ],
  styles: `
    .page {
      display: flex;
      flex-direction: column;
      gap: var(--app-space-4);
      max-width: 720px;
    }
    .note {
      margin: 0;
      color: var(--app-color-text-muted);
    }
    ion-button.btn-danger {
      --background: var(--app-status-critical-bg);
      --color: var(--app-status-critical-fg);
      --border-color: var(--app-status-critical-fg);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page page">
          <app-inner-header [title]="t('invitations.detail.title')" backLink="/app/convites" />
          @if (failed()) {
            <app-alert-banner tone="critical" [title]="t('invitations.detail.notFound')" />
          } @else if (!invitation()) {
            <app-skeleton-list [rows]="1" />
          } @else {
            @if (message(); as m) {
              <app-alert-banner [tone]="m.tone" [title]="t(m.key)" />
            }
            <app-invitation-card [invitation]="invitation()!" />
            @if (invitation()!.status === 'pending') {
              <p class="note">{{ t('invitations.detail.pendingNote') }}</p>
            }
          }
        </main>
      </ion-content>
      @if (invitation()?.status === 'pending') {
        <app-action-bar [ariaLabel]="t('invitations.detail.actions')" contentWidth="720px">
          <ion-button class="btn-danger" fill="outline" [disabled]="busy()" (click)="revoke()">
            {{ t('invitations.detail.revoke') }}
          </ion-button>
          <ion-button [disabled]="busy()" (click)="resend()">
            {{ t('invitations.detail.resend') }}
          </ion-button>
        </app-action-bar>
      }
    </ng-container>
  `,
})
export class InvitationDetailPage implements OnInit {
  private readonly invitations = inject(InvitationsService);
  private readonly confirm = inject(ConfirmDialogService);
  private readonly transloco = inject(TranslocoService);

  readonly id = input.required<string>();
  readonly invitation = signal<InvitationResponse | null>(null);
  readonly failed = signal(false);
  readonly busy = signal(false);
  readonly message = signal<Message | null>(null);

  async ngOnInit(): Promise<void> {
    const found = await this.invitations.find(this.id());
    if (!found) {
      this.failed.set(true);
      return;
    }
    this.invitation.set(found);
    if (history.state?.created)
      this.message.set({ tone: 'success', key: 'invitations.detail.sent' });
  }

  async resend(): Promise<void> {
    const current = this.invitation();
    if (!current) return;
    this.busy.set(true);
    const result = await this.invitations.resend(current.id);
    this.busy.set(false);
    if (result.ok) {
      this.invitation.set(result.data);
      this.message.set({ tone: 'success', key: 'invitations.detail.resent' });
    } else {
      this.message.set({ tone: 'critical', key: this.failureKey(result.status) });
    }
  }

  async revoke(): Promise<void> {
    const current = this.invitation();
    if (!current) return;
    const t = (key: string, params?: Record<string, string>) =>
      this.transloco.translate(key, params);
    const ok = await this.confirm.confirm({
      title: t('invitations.detail.revokeTitle', { email: current.email }),
      consequence: t('invitations.detail.revokeText'),
      confirmLabel: t('invitations.detail.revoke'),
      cancelLabel: t('common.cancel'),
    });
    if (!ok) return;
    this.busy.set(true);
    const result = await this.invitations.revoke(current.id);
    this.busy.set(false);
    if (result.ok) {
      this.invitation.set({ ...current, status: 'revoked' });
      this.message.set({ tone: 'success', key: 'invitations.detail.revoked' });
    } else {
      this.message.set({ tone: 'critical', key: this.failureKey(result.status) });
    }
  }

  private failureKey(status: number): string {
    return status === 409 ? 'invitations.detail.conflict' : 'invitations.detail.failed';
  }
}
