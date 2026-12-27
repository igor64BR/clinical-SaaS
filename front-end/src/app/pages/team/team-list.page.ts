import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { Router } from '@angular/router';
import { IonContent } from '@ionic/angular/ion-content';
import { TranslocoDirective } from '@jsverse/transloco';
import type { ProfessionalRegistryMemberResponse } from '../../api/generated/types.gen';
import { AppEmptyState } from '../../ui/empty-state/empty-state.component';
import { AppErrorState } from '../../ui/error-state/error-state.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { TeamMemberCard } from './member-card.component';
import { TeamService } from './team.service';

/** Clinicians of the active unit with the state of their professional registry (professional-registries.manage). */
@Component({
  selector: 'app-team-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    IonContent,
    AppEmptyState,
    AppErrorState,
    AppSkeletonList,
    TeamMemberCard,
  ],
  styles: `
    .page {
      display: flex;
      flex-direction: column;
      gap: var(--app-space-4);
      max-width: 720px;
    }
    .page .app-page__title {
      margin: 0;
    }
    .lead {
      margin: 0;
      color: var(--app-color-text-muted);
    }
    ul {
      display: grid;
      gap: var(--app-space-3);
      margin: 0;
      padding: 0;
      list-style: none;
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <ion-content>
        <main class="app-page page">
          <h1 class="app-page__title">{{ t('nav.equipe') }}</h1>
          <p class="lead">{{ t('team.list.lead') }}</p>
          @switch (state()) {
            @case ('forbidden') {
              <app-empty-state
                icon="lock"
                [title]="t('forbidden.title')"
                [description]="t('forbidden.message')"
              />
            }
            @case ('error') {
              <app-error-state (retry)="load()" />
            }
            @case ('ready') {
              @if (items().length === 0) {
                <app-empty-state
                  icon="users-round"
                  [title]="t('team.list.emptyTitle')"
                  [description]="t('team.list.emptyText')"
                />
              } @else {
                <ul>
                  @for (member of items(); track member.userId) {
                    <li>
                      <app-team-member-card
                        [member]="member"
                        [link]="true"
                        (activate)="open($event)"
                      />
                    </li>
                  }
                </ul>
              }
            }
            @default {
              <app-skeleton-list [rows]="3" />
            }
          }
        </main>
      </ion-content>
    </ng-container>
  `,
})
export class TeamListPage implements OnInit {
  private readonly team = inject(TeamService);
  private readonly router = inject(Router);

  protected readonly items = signal<ProfessionalRegistryMemberResponse[]>([]);
  protected readonly state = signal<'loading' | 'ready' | 'error' | 'forbidden'>('loading');

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    this.state.set('loading');
    const result = await this.team.list();
    if (!result.ok) {
      this.state.set(result.status === 403 ? 'forbidden' : 'error');
      return;
    }
    this.items.set(result.data);
    this.state.set('ready');
  }

  protected open(member: ProfessionalRegistryMemberResponse): void {
    void this.router.navigate(['/app/equipe', member.userId]);
  }
}
