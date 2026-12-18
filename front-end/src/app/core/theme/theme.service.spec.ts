import { TestBed } from '@angular/core/testing';
import { ThemeService } from './theme.service';

describe('ThemeService', () => {
  beforeEach(() => {
    localStorage.clear();
    document.documentElement.classList.remove('ion-palette-dark');
  });

  it('starts on system and applies no dark class when the system is light', () => {
    const theme = TestBed.inject(ThemeService);
    expect(theme.choice()).toBe('system');
    expect(document.documentElement.classList.contains('ion-palette-dark')).toBe(theme.isDark());
  });

  it('manual dark adds the palette class and persists', () => {
    const theme = TestBed.inject(ThemeService);
    theme.set('dark');
    expect(document.documentElement.classList.contains('ion-palette-dark')).toBe(true);
    expect(localStorage.getItem('clinical.theme')).toBe('dark');
  });

  it('manual light overrides the system', () => {
    const theme = TestBed.inject(ThemeService);
    theme.set('dark');
    theme.set('light');
    expect(document.documentElement.classList.contains('ion-palette-dark')).toBe(false);
  });

  it('system choice clears the stored value', () => {
    const theme = TestBed.inject(ThemeService);
    theme.set('dark');
    theme.set('system');
    expect(localStorage.getItem('clinical.theme')).toBeNull();
  });
});
