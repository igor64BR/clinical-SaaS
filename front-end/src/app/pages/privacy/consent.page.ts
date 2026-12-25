import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { Router } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import type { PrivacyStatusResponse } from '../../api/generated/types.gen';
import { SessionStore } from '../../core/session/session.store';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { PrivacyService } from './privacy.service';

/** Blocking acceptance screen, outside the shell: no navigation until terms and policy are accepted. */
@Component({
  selector: 'app-consent',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    IonContent,
    IonButton,
    AppAlertBanner,
    AppErrorState,
    AppSkeletonList,
  ],
  styles: `
    .page {
      display: flex;
      flex-direction: column;
      gap: var(--app-space-4);
      max-width: 560px;
      margin: 0 auto;
    }
    .page .app-page__title {
      margin: 0;
    }
    .lead {
      margin: 0;
      color: var(--app-color-text-muted);
    }
    .card {
      display: flex;
      align-items: flex-start;
      gap: var(--app-space-3);
      padding: var(--app-space-4);
      border-radius: var(--app-radius-lg);
      background: var(--app-color-surface-raised);
      box-shadow: var(--app-shadow-floating);
    }
    .card input {
      flex: none;
      width: 24px;
      height: 24px;
      margin: 0;
      accent-color: var(--app-color-primary);
    }
    .card label {
      display: flex;
      flex-direction: column;
      gap: var(--app-space-1);
      min-height: 44px;
      cursor: pointer;
    }
    .card a {
      color: var(--app-color-accent);
    }
    .version {
      color: var(--app-color-text-muted);
      font-size: var(--app-font-caption);
    }
    .actions {
      display: flex;
      flex-direction: column;
      gap: var(--app-space-2);
    }
    ion-button {
      margin: 0;
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page page">
          <h1 class="app-page__title">{{ t('privacy.consent.title') }}</h1>
          @if (failed()) {
            <app-error-state (retry)="load()" />
          } @else if (!status()) {
            <app-skeleton-list [rows]="3" />
          } @else {
            @let s = status()!;
            <p class="lead">{{ t('privacy.consent.lead', { name: s.patientName }) }}</p>
            <app-alert-banner tone="warning" [title]="t('privacy.consent.draft')" />
            <div class="card">
              <input
                id="terms"
                type="checkbox"
                [checked]="terms()"
                (change)="toggleTerms($event)"
              />
              <label for="terms">
                <span>{{ t('privacy.consent.termsLabel') }}</span>
                <a href="/legal/termos-de-uso.html" target="_blank" rel="noopener">{{
                  t('privacy.consent.read')
                }}</a>
                <span class="version">{{
                  t('privacy.consent.version', { version: s.termsVersion })
                }}</span>
              </label>
            </div>
            <div class="card">
              <input
                id="policy"
                type="checkbox"
                [checked]="policy()"
                (change)="togglePolicy($event)"
              />
              <label for="policy">
                <span>{{ t('privacy.consent.policyLabel') }}</span>
                <a href="/legal/politica-de-privacidade.html" target="_blank" rel="noopener">{{
                  t('privacy.consent.read')
                }}</a>
                <span class="version">{{
                  t('privacy.consent.version', { version: s.policyVersion })
                }}</span>
              </label>
            </div>
            @if (saveFailed()) {
              <app-alert-banner tone="critical" [title]="t('privacy.consent.saveFailed')" />
            }
            <div class="actions">
              <ion-button [disabled]="!terms() || !policy() || busy()" (click)="submit(s)">
                {{ t('privacy.consent.accept') }}
              </ion-button>
              <ion-button fill="outline" color="medium" (click)="leave()">
                {{ t('privacy.consent.leave') }}
              </ion-button>
            </div>
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class ConsentPage implements OnInit {
  private readonly privacy = inject(PrivacyService);
  private readonly session = inject(SessionStore);
  private readonly router = inject(Router);

  protected readonly status = signal<PrivacyStatusResponse | null>(null);
  protected readonly failed = signal(false);
  protected readonly saveFailed = signal(false);
  protected readonly busy = signal(false);
  protected readonly terms = signal(false);
  protected readonly policy = signal(false);

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    this.failed.set(false);
    const result = await this.privacy.status();
    if (!result.ok) {
      this.failed.set(true);
      return;
    }
    if (!result.data.consentRequired) {
      this.privacy.consentSettled.set(true);
      await this.router.navigateByUrl('/app');
      return;
    }
    this.status.set(result.data);
  }

  protected toggleTerms(event: Event): void {
    this.terms.set((event.target as HTMLInputElement).checked);
  }

  protected togglePolicy(event: Event): void {
    this.policy.set((event.target as HTMLInputElement).checked);
  }

  async submit(status: PrivacyStatusResponse): Promise<void> {
    if (!this.terms() || !this.policy() || this.busy()) return;
    this.busy.set(true);
    this.saveFailed.set(false);
    const terms = await this.privacy.accept('terms', status.termsVersion);
    const policy = terms.ok ? await this.privacy.accept('privacy', status.policyVersion) : terms;
    this.busy.set(false);
    if (!policy.ok) {
      this.saveFailed.set(true);
      return;
    }
    this.privacy.consentSettled.set(true);
    await this.router.navigateByUrl('/app');
  }

  protected async leave(): Promise<void> {
    await this.session.logout();
    await this.router.navigateByUrl('/entrar');
  }
}
