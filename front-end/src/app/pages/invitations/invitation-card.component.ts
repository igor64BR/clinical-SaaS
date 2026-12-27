import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import type { InvitationResponse } from '../../api/generated/types.gen';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { formatDate, invitationTone } from './invitation-rules';

/** One invitation as a card (same pattern as the LGPD requests). `link` makes it open the detail. */
@Component({
  selector: 'app-invitation-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [NgTemplateOutlet, TranslocoDirective, AppIcon, AppStatusBadge],
  styles: `
    :host {
      display: block;
    }
    .card {
      border-radius: var(--app-radius-lg);
      background: var(--app-color-surface-raised);
      color: var(--app-color-text);
      box-shadow: var(--app-shadow-floating);
    }
    .main {
      display: flex;
      align-items: center;
      gap: var(--app-space-3);
      width: 100%;
      min-height: 64px;
      padding: var(--app-space-3) var(--app-space-4);
      border: 0;
      border-radius: var(--app-radius-lg);
      background: transparent;
      color: inherit;
      font: inherit;
      text-align: start;
    }
    button.main {
      cursor: pointer;
    }
    button.main:focus-visible {
      outline: var(--app-focus-ring);
      outline-offset: 2px;
    }
    .body {
      display: flex;
      flex: 1;
      flex-direction: column;
      gap: var(--app-space-1);
      min-width: 0;
      overflow-wrap: anywhere;
    }
    .email {
      font-weight: 600;
    }
    .meta {
      color: var(--app-color-text-muted);
      font-size: var(--app-font-caption);
    }
    .chevron {
      flex: none;
      color: var(--app-color-text-muted);
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <div class="card" [attr.data-invitation-id]="invitation().id">
        @if (link()) {
          <button type="button" class="main" (click)="activate.emit(invitation())">
            <ng-container *ngTemplateOutlet="content" />
            <app-icon class="chevron" name="chevron-right" [size]="20" aria-hidden="true" />
          </button>
        } @else {
          <div class="main"><ng-container *ngTemplateOutlet="content" /></div>
        }
      </div>

      <ng-template #content>
        <span class="body">
          <span class="email">{{ invitation().email }}</span>
          <span class="meta"
            >{{ t('invitations.role.' + invitation().role) }} · {{ invitation().unitName }}</span
          >
          <span class="meta">
            @if (invitation().status === 'pending') {
              {{ t('invitations.card.expiresAt', { date: expires() }) }}
            } @else {
              {{ t('invitations.card.sentAt', { date: created() }) }}
            }
          </span>
        </span>
        <app-status-badge
          [tone]="tone()"
          [label]="t('invitations.status.' + invitation().status)"
          [withIcon]="true"
        />
      </ng-template>
    </ng-container>
  `,
})
export class InvitationCard {
  readonly invitation = input.required<InvitationResponse>();
  readonly link = input(false);
  readonly activate = output<InvitationResponse>();

  protected readonly tone = computed(() => invitationTone(this.invitation().status));
  protected readonly expires = computed(() => formatDate(this.invitation().expiresAt));
  protected readonly created = computed(() => formatDate(this.invitation().createdAt));
}
