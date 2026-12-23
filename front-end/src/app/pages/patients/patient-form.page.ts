import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  signal,
  type OnInit,
} from '@angular/core';
import { Router } from '@angular/router';
import { TranslocoDirective } from '@jsverse/transloco';
import type { PatientResponse } from '../../api/generated/types.gen';
import { AppAlertBanner } from '../../ui/alert-banner/alert-banner.component';
import { AppInnerHeader } from '../../ui/inner-header/inner-header.component';
import { AppSkeletonList } from '../../ui/skeleton-list/skeleton-list.component';
import { PatientFormComponent } from './patient-form.component';
import { PatientsService } from './patients.service';

/** Register (`/pacientes/novo`) or edit (`/pacientes/:id/editar`). */
@Component({
  selector: 'app-patient-form-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslocoDirective,
    AppInnerHeader,
    AppAlertBanner,
    AppSkeletonList,
    PatientFormComponent,
  ],
  styles: `
    :host {
      display: block;
      max-width: 720px;
    }
  `,
  template: `
    <ng-container *transloco="let t">
      <app-inner-header
        [title]="t(id() ? 'patients.editTitle' : 'patients.newTitle')"
        [backLink]="id() ? '/app/pacientes/' + id() : '/app/pacientes'"
      />
      @if (loadFailed()) {
        <app-alert-banner tone="critical" [title]="t('patients.loadFailed')" />
      } @else if (id() && !patient()) {
        <app-skeleton-list [rows]="4" />
      } @else {
        <app-patient-form
          [patient]="patient()"
          [focusField]="focus()"
          (saved)="saved($event)"
          (cancelled)="cancel()"
        />
      }
    </ng-container>
  `,
})
export class PatientFormPage implements OnInit {
  /** Route param; absent on `/pacientes/novo`. */
  readonly id = input<string>();
  /** Query param `?focus=`: field to focus when editing (set by the record's pencils). */
  readonly focus = input<string>();

  private readonly router = inject(Router);
  private readonly patients = inject(PatientsService);

  readonly patient = signal<PatientResponse | null>(null);
  readonly loadFailed = signal(false);

  async ngOnInit(): Promise<void> {
    const id = this.id();
    if (!id) return;
    const result = await this.patients.get(id);
    if (result.ok) this.patient.set(result.data);
    else this.loadFailed.set(true);
  }

  saved(patient: PatientResponse): void {
    void this.router.navigate(['/app/pacientes', patient.id], {
      queryParamsHandling: 'merge',
      queryParams: { focus: null },
    });
  }

  cancel(): void {
    const id = this.id();
    void this.router.navigate(id ? ['/app/pacientes', id] : ['/app/pacientes'], {
      queryParamsHandling: 'merge',
      queryParams: { focus: null },
    });
  }
}
