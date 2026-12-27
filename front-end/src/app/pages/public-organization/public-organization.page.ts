import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, Router } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import { SessionStore } from '../../core/session/session.store';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppIcon } from '../../ui/icon/icon.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import {
  formatAddress,
  formatCep,
  formatDuration,
  normalizeSlug,
  telLink,
  whatsAppLink,
} from './public-organization-format';
import { PublicOrganizationService, type PublicPageResult } from './public-organization.service';

/** Where "Agendar consulta" leads; a fixed internal path, never taken from the URL. */
export const BOOKING_PATH = '/app/agendar';

/** Anonymous page of the organization opened from its link or QR code (RF-BUS-01). No prices. */
@Component({
  selector: 'app-public-organization',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    IonContent,
    IonButton,
    AppIcon,
    AppEmptyState,
    AppErrorState,
    AppSkeletonList,
  ],
  styleUrl: './public-organization.page.scss',
  template: `
    <ng-container *transloco="let t; prefix: 'publicPage'">
      <ion-content>
        <main class="app-page public">
          @switch (state()?.kind) {
            @case (undefined) {
              <app-skeleton-list [rows]="4" [attr.aria-label]="t('loading')" />
            }
            @case ('not-found') {
              <app-empty-state
                icon="search-x"
                [title]="t('notFound.title')"
                [description]="t('notFound.description')"
                [actionLabel]="t('notFound.action')"
                (action)="home()"
              />
            }
            @case ('rate-limited') {
              <app-error-state
                [title]="t('rateLimited.title')"
                [description]="t('rateLimited.description')"
                (retry)="load()"
              />
            }
            @case ('error') {
              <app-error-state (retry)="load()" />
            }
            @case ('ok') {
              @if (page(); as p) {
                <header class="public__head">
                  <h1 class="app-page__title">{{ p.name }}</h1>
                  <p class="app-page__lead">{{ t('lead') }}</p>
                </header>
                <div class="public__cols">
                  <section class="public__section" aria-labelledby="units-title">
                    <h2 id="units-title" class="public__section-title">{{ t('units') }}</h2>
                    @for (unit of units(); track unit.id) {
                      <article class="card">
                        <h3 class="card__title">{{ unit.name }}</h3>
                        <p class="card__line">
                          <app-icon name="building-2" [size]="20" />
                          <span>{{ unit.address }}, {{ t('cep', { cep: unit.cep }) }}</span>
                        </p>
                        @if (unit.tel || unit.whatsApp) {
                          <div class="card__actions">
                            @if (unit.tel) {
                              <a class="contact" [href]="unit.tel">
                                <app-icon name="phone" [size]="20" />{{ t('call') }}
                              </a>
                            }
                            @if (unit.whatsApp) {
                              <a
                                class="contact"
                                [href]="unit.whatsApp"
                                target="_blank"
                                rel="noopener noreferrer"
                              >
                                <app-icon name="message-circle" [size]="20" />{{ t('whatsApp') }}
                              </a>
                            }
                          </div>
                        }
                      </article>
                    } @empty {
                      <p class="public__empty">{{ t('noUnits') }}</p>
                    }
                  </section>
                  <section class="public__section" aria-labelledby="services-title">
                    <h2 id="services-title" class="public__section-title">{{ t('services') }}</h2>
                    @if (services().length) {
                      <ul class="services">
                        @for (service of services(); track service.id) {
                          <li class="services__item">
                            <span class="services__name">{{ service.name }}</span>
                            <span class="services__duration">
                              <app-icon name="clock" [size]="20" />{{
                                t(service.duration.key, service.duration.params)
                              }}
                            </span>
                          </li>
                        }
                      </ul>
                    } @else {
                      <p class="public__empty">{{ t('noServices') }}</p>
                    }
                  </section>
                </div>
                <div class="public__cta">
                  <ion-button expand="block" (click)="book()">
                    <app-icon slot="start" name="calendar-check" [size]="20" />
                    {{ t('book') }}
                  </ion-button>
                </div>
              }
            }
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class PublicOrganizationPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(PublicOrganizationService);
  private readonly session = inject(SessionStore);
  private readonly title = inject(Title);

  readonly state = signal<PublicPageResult | null>(null);
  readonly page = computed(() => {
    const s = this.state();
    return s?.kind === 'ok' ? s.page : null;
  });
  /** Only the public fields are mapped to the view; anything else in the payload is dropped. */
  readonly units = computed(() =>
    (this.page()?.units ?? []).map((u) => ({
      id: u.id,
      name: u.name,
      address: formatAddress(u),
      cep: formatCep(u.cep),
      tel: telLink(u.phone),
      whatsApp: whatsAppLink(u.whatsApp),
    })),
  );
  readonly services = computed(() =>
    (this.page()?.services ?? []).map((s) => ({
      id: s.id,
      name: s.name,
      duration: formatDuration(s.durationMinutes),
    })),
  );

  private slug = '';

  private readonly params = this.route.paramMap.pipe(takeUntilDestroyed());

  ngOnInit(): void {
    // The redirect to the normalized slug reuses this component, so follow the param stream.
    this.params.subscribe((params) => {
      const raw = params.get('slug') ?? '';
      this.slug = normalizeSlug(raw);
      if (this.slug !== raw) {
        void this.router.navigate(['/c', this.slug], { replaceUrl: true });
        return;
      }
      void this.load();
    });
  }

  async load(): Promise<void> {
    this.state.set(null);
    const result = await this.api.load(this.slug);
    this.state.set(result);
    if (result.kind === 'ok') this.title.setTitle(result.page.name);
  }

  async book(): Promise<void> {
    if (this.session.isAuthenticated()) {
      await this.router.navigateByUrl(BOOKING_PATH);
      return;
    }
    await this.router.navigate(['/entrar'], { queryParams: { returnUrl: BOOKING_PATH } });
  }

  async home(): Promise<void> {
    await this.router.navigateByUrl('/');
  }
}
