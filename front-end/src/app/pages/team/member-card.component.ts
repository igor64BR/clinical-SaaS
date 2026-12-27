import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import type { ProfessionalRegistryMemberResponse } from '../../api/generated/types.gen';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { formatRegistry, registryStatus, statusTone } from './team-rules';

/** Card of one team member (DS rule: every list item is a card, like Pedidos LGPD): name, role, registry badge, chevron. */
@Component({
  selector: 'app-team-member-card',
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
    .name {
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
      <div class="card" [attr.data-user-id]="member().userId">
        @if (link()) {
          <button type="button" class="main" (click)="activate.emit(member())">
            <ng-container *ngTemplateOutlet="content" />
            <app-icon class="chevron" name="chevron-right" [size]="20" aria-hidden="true" />
          </button>
        } @else {
          <div class="main"><ng-container *ngTemplateOutlet="content" /></div>
        }
      </div>

      <ng-template #content>
        <span class="body">
          <span class="name">{{ member().fullName }}</span>
          <span class="meta">{{ t('team.role.' + member().role) }}</span>
          <span class="meta">{{ registry() ?? t('team.card.noNumber') }}</span>
        </span>
        <app-status-badge
          [tone]="tone()"
          [label]="t('team.status.' + status())"
          [withIcon]="true"
        />
      </ng-template>
    </ng-container>
  `,
})
export class TeamMemberCard {
  readonly member = input.required<ProfessionalRegistryMemberResponse>();
  /** The whole card opens the member sheet. */
  readonly link = input(false);
  readonly activate = output<ProfessionalRegistryMemberResponse>();

  protected readonly status = computed(() => registryStatus(this.member()));
  protected readonly tone = computed(() => statusTone(this.status()));
  protected readonly registry = computed(() => formatRegistry(this.member()));
}
