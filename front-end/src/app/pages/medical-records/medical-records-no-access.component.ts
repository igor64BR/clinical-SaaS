import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IonButton } from '@ionic/angular/ion-button';
import { TranslocoDirective } from '@jsverse/transloco';
import { AppIcon } from '../../ui/icon/icon.component';

/** Friendly "no access" screen. Carries no patient or clinical data, so nothing can leak. */
@Component({
  selector: 'app-medical-records-no-access',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslocoDirective, RouterLink, IonButton, AppIcon],
  styleUrl: './record.styles.scss',
  template: `
    <section class="state" *transloco="let t">
      <app-icon name="lock" [size]="24" />
      <h2>{{ t('medicalRecords.noAccess.title') }}</h2>
      <p>{{ t('medicalRecords.noAccess.message') }}</p>
      <ion-button fill="solid" color="secondary" routerLink="/app/pacientes">{{
        t('medicalRecords.noAccess.back')
      }}</ion-button>
    </section>
  `,
})
export class MedicalRecordsNoAccess {}
