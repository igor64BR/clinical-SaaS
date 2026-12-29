import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  OnInit,
  signal,
} from '@angular/core';
import { IonButton } from '@ionic/angular/ion-button';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import type { ProfessionalRegistryMemberResponse } from '../../api/generated/types.gen';
import { AppActionBar } from '../../ui/action-bar/action-bar.component';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { ConfirmDialogService } from '../../ui/confirm-dialog/confirm-dialog.service';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { AppStatusBadge } from '../../ui/status-badge/status-badge.component';
import { AppTextField } from '../../ui/text-field/text-field.component';
import { TeamMemberCard } from './member-card.component';
import { TeamService } from './team.service';
import {
  canInactivate,
  canValidate,
  isValidNumber,
  registryStatus,
  statusTone,
  UFS,
} from './team-rules';

interface Message {
  tone: 'success' | 'critical';
  key: string;
}

/**
 * Member sheet: "Registro profissional" (RF-IAM-14). The admin saves CRO + UF, validates or inactivates (with confirmation).
 * Shows registry data only; never clinical data.
 */
@Component({
  selector: 'app-team-member',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    IonContent,
    IonButton,
    AppActionBar,
    AppAlertBanner,
    AppInnerHeader,
    AppSkeletonList,
    AppStatusBadge,
    AppTextField,
    TeamMemberCard,
  ],
  styles: `
    .page {
      display: flex;
      flex-direction: column;
      gap: var(--app-space-4);
      max-width: 720px;
    }
    section {
      display: flex;
      flex-direction: column;
      gap: var(--app-space-3);
      padding: var(--app-space-4);
      border-radius: var(--app-radius-lg);
      background: var(--app-color-surface-raised);
      box-shadow: var(--app-shadow-floating);
    }
    .head {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--app-space-3);
    }
    h2 {
      margin: 0;
      font-size: var(--app-font-title-small, 1.125rem);
    }
    .row {
      display: grid;
      grid-template-columns: 1fr 96px;
      gap: var(--app-space-3);
    }
    form {
      display: flex;
      flex-direction: column;
      gap: var(--app-space-3);
    }
    .note {
      margin: 0;
      color: var(--app-color-text-muted);
      font-size: var(--app-font-label);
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
          <app-inner-header [title]="t('team.member.title')" backLink="/app/equipe" />
          @if (failed()) {
            <app-alert-banner tone="critical" [title]="t('team.member.notFound')" />
          } @else if (!member()) {
            <app-skeleton-list [rows]="2" />
          } @else {
            @let m = member()!;
            @if (message(); as msg) {
              <app-alert-banner [tone]="msg.tone" [title]="t(msg.key)" />
            }
            <app-team-member-card [member]="m" />
            <section [attr.aria-label]="t('team.registry.title')">
              <div class="head">
                <h2>{{ t('team.registry.title') }}</h2>
                <app-status-badge
                  [tone]="tone()"
                  [label]="t('team.status.' + status())"
                  [withIcon]="true"
                />
              </div>
              <p class="note">{{ t('team.registry.note.' + status()) }}</p>
              <form (submit)="$event.preventDefault(); save()">
                <div class="row">
                  <app-text-field
                    [label]="t('team.registry.number')"
                    [required]="true"
                    [requiredLabel]="t('team.required')"
                    [error]="numberError() ? t('team.registry.numberInvalid') : ''"
                  >
                    <input
                      inputmode="numeric"
                      autocomplete="off"
                      [value]="number()"
                      (input)="number.set($any($event.target).value)"
                    />
                  </app-text-field>
                  <app-text-field
                    [label]="t('team.registry.uf')"
                    [required]="true"
                    [requiredLabel]="t('team.required')"
                  >
                    <select [value]="uf()" (change)="uf.set($any($event.target).value)">
                      <option value=""></option>
                      @for (code of ufs; track code) {
                        <option [value]="code" [selected]="code === uf()">{{ code }}</option>
                      }
                    </select>
                  </app-text-field>
                </div>
                <p class="note">{{ t('team.registry.council') }}</p>
                <ion-button
                  type="submit"
                  fill="outline"
                  expand="block"
                  [disabled]="busy() || !formValid() || !dirty()"
                >
                  {{ t('team.registry.save') }}
                </ion-button>
              </form>
            </section>
          }
        </main>
      </ion-content>
      @if (member(); as m) {
        @if (showInactivate() || showValidate()) {
          <app-action-bar [ariaLabel]="t('team.actions')" contentWidth="720px">
            @if (showInactivate()) {
              <ion-button
                class="btn-danger"
                fill="outline"
                [disabled]="busy()"
                (click)="inactivate(m)"
              >
                {{ t('team.registry.inactivate') }}
              </ion-button>
            }
            @if (showValidate()) {
              <ion-button [disabled]="busy()" (click)="validate(m)">
                {{ t('team.registry.validate') }}
              </ion-button>
            }
          </app-action-bar>
        }
      }
    </ng-container>
  `,
})
export class TeamMemberPage implements OnInit {
  readonly userId = input.required<string>();

  private readonly team = inject(TeamService);
  private readonly confirm = inject(ConfirmDialogService);
  private readonly transloco = inject(TranslocoService);

  protected readonly ufs = UFS;
  protected readonly member = signal<ProfessionalRegistryMemberResponse | null>(null);
  protected readonly failed = signal(false);
  protected readonly busy = signal(false);
  protected readonly message = signal<Message | null>(null);
  protected readonly number = signal('');
  protected readonly uf = signal('');

  protected readonly status = computed(() => {
    const current = this.member();
    return current ? registryStatus(current) : 'pending';
  });
  protected readonly tone = computed(() => statusTone(this.status()));
  protected readonly formValid = computed(() => isValidNumber(this.number()) && this.uf() !== '');
  protected readonly numberError = computed(
    () => this.number() !== '' && !isValidNumber(this.number()),
  );
  protected readonly dirty = computed(() => {
    const current = this.member();
    return (
      !!current &&
      (this.number().trim() !== (current.number ?? '') || this.uf() !== (current.uf ?? ''))
    );
  });
  protected readonly showValidate = computed(() => {
    const current = this.member();
    return !!current && canValidate(current, this.dirty());
  });
  protected readonly showInactivate = computed(() => {
    const current = this.member();
    return !!current && canInactivate(current);
  });

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    const result = await this.team.get(this.userId());
    if (!result.ok) {
      this.failed.set(true);
      return;
    }
    this.apply(result.data);
  }

  protected save(): Promise<void> {
    return this.run(
      () => this.team.save(this.userId(), this.number(), this.uf()),
      'team.message.saved',
    );
  }

  protected validate(member: ProfessionalRegistryMemberResponse): Promise<void> {
    return this.run(() => this.team.validate(member.userId), 'team.message.validated');
  }

  protected async inactivate(member: ProfessionalRegistryMemberResponse): Promise<void> {
    const t = (key: string, params?: object): string => this.transloco.translate(key, params);
    const confirmed = await this.confirm.confirm({
      title: t('team.confirm.title', { name: member.fullName }),
      consequence: t('team.confirm.text'),
      confirmLabel: t('team.registry.inactivate'),
      cancelLabel: t('team.confirm.cancel'),
    });
    if (confirmed)
      await this.run(() => this.team.inactivate(member.userId), 'team.message.inactivated');
  }

  private apply(member: ProfessionalRegistryMemberResponse): void {
    this.member.set(member);
    this.number.set(member.number ?? '');
    this.uf.set(member.uf ?? '');
  }

  private async run(
    call: () => Promise<
      | { ok: true; data: ProfessionalRegistryMemberResponse }
      | { ok: false; status: number; errors: Record<string, string[]> }
    >,
    successKey: string,
  ): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    this.message.set(null);
    const result = await call();
    this.busy.set(false);
    if (!result.ok) {
      this.message.set({
        tone: 'critical',
        key: result.status === 403 ? 'team.message.forbidden' : 'team.message.failed',
      });
      return;
    }
    this.apply(result.data);
    this.message.set({ tone: 'success', key: successKey });
  }
}
