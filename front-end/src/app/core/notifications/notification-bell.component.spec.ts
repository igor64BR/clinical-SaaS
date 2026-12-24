import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { translocoTesting } from '../../i18n/testing';
import { NotificationBell } from './notification-bell.component';
import { NotificationsService } from './notifications.service';

function render(state: { enabled: boolean; unread: number }) {
  TestBed.configureTestingModule({
    imports: [translocoTesting()],
    providers: [
      provideRouter([]),
      {
        provide: NotificationsService,
        useValue: { enabled: signal(state.enabled), unread: signal(state.unread) },
      },
    ],
  });
  const fixture = TestBed.createComponent(NotificationBell);
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

const badge = (el: HTMLElement) => el.querySelector('[data-testid="notification-badge"]');

describe('NotificationBell', () => {
  it('shows the count and names it for screen readers', () => {
    const el = render({ enabled: true, unread: 3 });
    expect(badge(el)?.textContent?.trim()).toBe('3');
    expect(el.querySelector('ion-button')?.getAttribute('aria-label')).toBe(
      'Notificações, 3 não lidas',
    );
  });

  it('caps the badge at 99+', () => {
    expect(badge(render({ enabled: true, unread: 150 }))?.textContent?.trim()).toBe('99+');
  });

  it('hides the badge when there is nothing unread', () => {
    const el = render({ enabled: true, unread: 0 });
    expect(badge(el)).toBeNull();
    expect(el.querySelector('ion-button')?.getAttribute('aria-label')).toBe('Notificações');
  });

  it('renders nothing without permission or tenant', () => {
    expect(render({ enabled: false, unread: 5 }).querySelector('ion-button')).toBeNull();
  });
});
