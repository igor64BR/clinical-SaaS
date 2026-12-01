import { TestBed } from '@angular/core/testing';
import { provideIonicAngular } from '@ionic/angular';
import { TRANSLOCO_MISSING_HANDLER, TranslocoMissingHandler } from '@jsverse/transloco';
import { translocoTesting } from '../../i18n/testing';
import { HomePage } from './home.page';

class ThrowingMissingHandler implements TranslocoMissingHandler {
  handle(key: string): never {
    throw new Error(`Missing translation key: ${key}`);
  }
}

describe('HomePage', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [HomePage, translocoTesting()],
      providers: [
        provideIonicAngular(),
        { provide: TRANSLOCO_MISSING_HANDLER, useClass: ThrowingMissingHandler },
      ],
    }).compileComponents();
  });

  it('renders the title from the pt-BR dictionary', async () => {
    const fixture = TestBed.createComponent(HomePage);
    await fixture.whenStable();
    fixture.detectChanges();

    const title = (fixture.nativeElement as HTMLElement).querySelector('ion-title');
    expect(title?.textContent?.trim()).toBe('Clínica');
  });

  it('uses only keys present in the pt-BR dictionary', async () => {
    const fixture = TestBed.createComponent(HomePage);

    await expect(fixture.whenStable().then(() => fixture.detectChanges())).resolves.not.toThrow();
  });
});
