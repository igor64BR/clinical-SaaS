import { ChangeDetectionStrategy, Component, inject, input, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import type { PublicOrganizationPageResponse } from '../../api/generated/types.gen';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import {
  formatAddress,
  formatPhone,
  telLink,
  toMinutes,
  whatsAppLink,
} from './public-business-rules';
import { PublicBusinessService } from './public-business.service';

type State = 'loading' | 'ready' | 'not-found' | 'failed';

/** W-BUS-01: public page of the organization, opened by link or QR, no session. */
@Component({
  selector: 'app-public-business',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    TranslocoDirective,
    IonContent,
    IonButton,
    AppIcon,
    AppEmptyState,
    AppErrorState,
    AppSkeletonList,
  ],
  styles: `
    .app-page__title {
      margin-bottom: var(--app-space-2);
    }
    section {
      margin-top: var(--app-space-4);
    }
    h2 {
      font: var(--app-font-body);
      font-weight: 600;
      margin: 0 0 var(--app-space-2);
    }
    ul {
      list-style: none;
      margin: 0;
      padding: 0;
      display: grid;
      gap: var(--app-space-2);
    }
    .unit {
      border: 1px solid var(--app-color-border);
      border-radius: var(--app-radius-md);
      background: var(--app-color-surface);
      padding: var(--app-space-3);
    }
    .unit h3 {
      font: var(--app-font-body);
      font-weight: 600;
      margin: 0 0 var(--app-space-1);
    }
    .unit p {
      margin: 0 0 var(--app-space-2);
      color: var(--app-color-text-muted);
    }
    .contacts {
      display: flex;
      flex-wrap: wrap;
      gap: var(--app-space-2) var(--app-space-4);
    }
    .contacts a {
      display: inline-flex;
      align-items: center;
      gap: var(--app-space-1);
      min-height: 44px;
      color: var(--app-color-accent);
    }
    .service {
      display: flex;
      justify-content: space-between;
      gap: var(--app-space-2);
      padding: var(--app-space-2) 0;
      border-bottom: 1px solid var(--app-color-border);
    }
    .service span:last-child {
      color: var(--app-color-text-muted);
      white-space: nowrap;
    }
    .book {
      margin-top: var(--app-space-4);
    }
    .book ion-button {
      width: 100%;
    }
    .hint {
      font: var(--app-font-caption);
      color: var(--app-color-text-muted);
      margin: var(--app-space-2) 0 0;
    }
    @media (min-width: 992px) {
      .units-list {
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }
      .book ion-button {
        width: auto;
      }
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page">
          @switch (state()) {
            @case ('loading') {
              <app-skeleton-list [rows]="4" />
            }
            @case ('not-found') {
              <app-empty-state
                icon="search-x"
                [title]="t('publicPage.notFound')"
                [description]="t('publicPage.notFoundHint')"
              />
            }
            @case ('failed') {
              <app-error-state
                [title]="t('publicPage.loadFailed')"
                [description]="t('publicPage.loadFailedHint')"
                (retry)="load()"
              />
            }
            @case ('ready') {
              @if (page(); as p) {
                <h1 class="app-page__title">{{ p.name }}</h1>

                <div class="book">
                  <ion-button routerLink="/app/agendar">
                    <app-icon slot="start" name="calendar-plus" />
                    {{ t('publicPage.book') }}
                  </ion-button>
                  <p class="hint">{{ t('publicPage.bookHint') }}</p>
                </div>

                <section aria-labelledby="units-title">
                  <h2 id="units-title">{{ t('publicPage.units') }}</h2>
                  @if (p.units.length === 0) {
                    <p class="hint">{{ t('publicPage.noUnits') }}</p>
                  }
                  <ul class="units-list">
                    @for (unit of p.units; track unit.id) {
                      <li class="unit">
                        <h3>{{ unit.name }}</h3>
                        <p>{{ address(unit) }}</p>
                        <div class="contacts">
                          @if (unit.phone; as phone) {
                            <a
                              [href]="tel(phone)"
                              [attr.aria-label]="t('publicPage.call', { phone: phoneLabel(phone) })"
                            >
                              <app-icon name="phone" />{{ phoneLabel(phone) }}
                            </a>
                          }
                          @if (unit.whatsApp; as wa) {
                            <a
                              [href]="whatsApp(wa)"
                              target="_blank"
                              rel="noopener"
                              [attr.aria-label]="
                                t('publicPage.whatsApp', { phone: phoneLabel(wa) })
                              "
                            >
                              <app-icon name="message-circle" />{{ t('publicPage.whatsAppShort') }}
                            </a>
                          }
                        </div>
                      </li>
                    }
                  </ul>
                </section>

                <section aria-labelledby="services-title">
                  <h2 id="services-title">{{ t('publicPage.services') }}</h2>
                  @if (p.services.length === 0) {
                    <p class="hint">{{ t('publicPage.noServices') }}</p>
                  }
                  <ul>
                    @for (service of p.services; track service.id) {
                      <li class="service">
                        <span>{{ service.name }}</span>
                        <span>{{
                          t('publicPage.duration', { minutes: minutes(service.durationMinutes) })
                        }}</span>
                      </li>
                    }
                  </ul>
                </section>
              }
            }
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class PublicBusinessPage implements OnInit {
  private readonly service = inject(PublicBusinessService);

  /** Route param (withComponentInputBinding). */
  readonly slug = input.required<string>();

  readonly state = signal<State>('loading');
  readonly page = signal<PublicOrganizationPageResponse | null>(null);

  readonly address = formatAddress;
  readonly tel = telLink;
  readonly whatsApp = whatsAppLink;
  readonly phoneLabel = formatPhone;
  readonly minutes = toMinutes;

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    this.state.set('loading');
    const result = await this.service.load(this.slug());
    if (result.kind === 'ok') {
      this.page.set(result.page);
      this.state.set('ready');
      return;
    }
    this.state.set(result.kind);
  }
}
