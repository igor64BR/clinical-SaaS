import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { TranslocoDirective } from '@jsverse/transloco';
import type { PrivacyRequestResponse } from '../../api/generated/types.gen';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { dueState, formatDate, statusTone } from './privacy-rules';

const EXPORT_READY = 'export_ready';

/**
 * Card for one data-subject request (DS rule: every list item is a card, like Pacientes).
 * `staff` adds the patient name and makes the card open the detail. Projected content is the footer.
 */
@Component({
  selector: 'app-privacy-request-card',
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
    .type {
      font-weight: 600;
    }
    .meta {
      color: var(--app-color-text-muted);
      font-size: var(--app-font-caption);
    }
    .due--soon,
    .due--overdue {
      color: var(--app-status-critical-fg);
      font-weight: 600;
    }
    .due--soon {
      color: var(--app-status-warning-fg);
    }
    .text {
      margin: 0;
      font-size: var(--app-font-label);
    }
    .chevron {
      flex: none;
      color: var(--app-color-text-muted);
    }
    .footer {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: var(--app-space-2);
      padding: 0 var(--app-space-4) var(--app-space-3);
    }
    .footer:empty {
      display: none;
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <div class="card" [attr.data-request-id]="request().id">
        @if (link()) {
          <button type="button" class="main" (click)="activate.emit(request())">
            <ng-container *ngTemplateOutlet="content" />
            <app-icon class="chevron" name="chevron-right" [size]="20" aria-hidden="true" />
          </button>
        } @else {
          <div class="main"><ng-container *ngTemplateOutlet="content" /></div>
        }
        <div class="footer"><ng-content /></div>
      </div>

      <ng-template #content>
        <span class="body">
          @if (staff()) {
            <span class="name">{{ request().patientName }}</span>
          }
          <span class="type">{{ t('privacy.type.' + request().type) }}</span>
          <span class="meta">{{ t('privacy.card.openedAt', { date: opened() }) }}</span>
          @if (due() !== 'closed') {
            <span class="meta" [class]="'meta due--' + due()">
              @switch (due()) {
                @case ('overdue') {
                  {{ t('privacy.card.overdue', { date: deadline() }) }}
                }
                @case ('soon') {
                  {{ t('privacy.card.dueSoon', { date: deadline() }) }}
                }
                @default {
                  {{ t('privacy.card.dueAt', { date: deadline() }) }}
                }
              }
            </span>
          }
          @if (request().details) {
            <span class="text">{{ request().details }}</span>
          }
          @if (answer(); as text) {
            <span class="text"
              ><strong>{{ t('privacy.card.response') }}:</strong> {{ text }}</span
            >
          } @else if (request().type === 'export' && request().status === 'done') {
            <span class="text">{{ t('privacy.card.exportReady') }}</span>
          }
        </span>
        <app-status-badge
          [tone]="tone()"
          [label]="t('privacy.status.' + request().status)"
          [withIcon]="true"
        />
      </ng-template>
    </ng-container>
  `,
})
export class PrivacyRequestCard {
  readonly request = input.required<PrivacyRequestResponse>();
  /** Staff view: shows the patient name. */
  readonly staff = input(false);
  /** The whole card opens the detail. */
  readonly link = input(false);
  readonly now = input(new Date());
  readonly activate = output<PrivacyRequestResponse>();

  protected readonly due = computed(() => dueState(this.request(), this.now()));
  /** The API closes an export on the spot with the code `export_ready`: not a text for people. */
  protected readonly answer = computed(() => {
    const text = this.request().response;
    return text && text !== EXPORT_READY ? text : '';
  });
  protected readonly tone = computed(() => statusTone(this.request().status));
  protected readonly opened = computed(() => formatDate(this.request().openedAt));
  protected readonly deadline = computed(() => formatDate(this.request().dueAt));
}
