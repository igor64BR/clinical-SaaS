import { ChangeDetectionStrategy, Component } from '@angular/core';
import { IonApp } from '@ionic/angular/ion-app';
import { AppConfirmDialog } from './ui/confirm-dialog/confirm-dialog.component';
import { IonRouterOutlet } from '@ionic/angular/ion-router-outlet';

@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [IonApp, IonRouterOutlet, AppConfirmDialog],
  template: `<ion-app><ion-router-outlet /><app-confirm-dialog /></ion-app>`,
})
export class App {}
