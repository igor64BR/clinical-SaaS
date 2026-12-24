import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { TranslocoDirective } from '@jsverse/transloco';
import { AppIcon } from '../../ui/icon/icon.component';
import { badgeLabel } from './relative-time';
import { NotificationsService } from './notifications.service';

/** Shell bell: unread counter, opens the notifications center. Hidden without permission or tenant. */
@Component({
  selector: 'app-notification-bell',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [IonButton, RouterLink, AppIcon, TranslocoDirective],
  styles: `
    /* The badge sits outside ion-button: its native button clips overflow. */
    .bell {
      position: relative;
      display: inline-flex;
      margin-inline-end: var(--app-space-1);
    }
    .badge {
      position: absolute;
      inset-block-start: 0;
      inset-inline-end: -4px;
      min-width: 16px;
      padding: 0 var(--app-space-1);
      border: 1px solid var(--app-status-critical-border);
      border-radius: var(--app-radius-pill);
      background: var(--app-status-critical-bg);
      color: var(--app-status-critical-fg);
      font-size: var(--app-font-caption);
      font-weight: 600;
      line-height: 14px;
      text-align: center;
      pointer-events: none;
    }
  `,
  template: `
    @if (notifications.enabled()) {
      <ng-container *transloco="let t">
        <span class="bell">
          <ion-button
            fill="clear"
            routerLink="/app/notificacoes"
            [attr.aria-label]="label(t)"
            data-testid="notification-bell"
          >
            <app-icon slot="icon-only" name="bell" [size]="24" />
          </ion-button>
          @if (notifications.unread() > 0) {
            <span class="badge" data-testid="notification-badge" aria-hidden="true">{{
              badge()
            }}</span>
          }
        </span>
      </ng-container>
    }
  `,
})
export class NotificationBell {
  protected readonly notifications = inject(NotificationsService);
  protected readonly badge = computed(() => badgeLabel(this.notifications.unread()));

  protected label(t: (key: string, params?: object) => string): string {
    const count = this.notifications.unread();
    if (count === 0) return t('notifications.bell');
    return count === 1
      ? t('notifications.bellUnreadOne')
      : t('notifications.bellUnread', { count: this.badge() });
  }
}
