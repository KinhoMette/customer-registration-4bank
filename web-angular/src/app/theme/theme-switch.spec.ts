import { TestBed } from '@angular/core/testing';

import { THEME_STORAGE_KEY, ThemeSwitch } from './theme-switch';

describe('ThemeSwitch', () => {
  beforeEach(() => {
    localStorage.clear();
    document.documentElement.removeAttribute('data-theme');
  });

  function buttons(root: HTMLElement): HTMLButtonElement[] {
    return Array.from(root.querySelectorAll('button'));
  }

  it('defaults to system with no data-theme and nothing stored', async () => {
    const fixture = TestBed.createComponent(ThemeSwitch);
    await fixture.whenStable();
    const [, , system] = buttons(fixture.nativeElement);
    expect(system.getAttribute('aria-pressed')).toBe('true');
    expect(document.documentElement.hasAttribute('data-theme')).toBe(false);
    expect(localStorage.length).toBe(0);
  });

  it('applies dark, stores only the theme value, and clears it on system', async () => {
    const fixture = TestBed.createComponent(ThemeSwitch);
    await fixture.whenStable();
    const [, dark, system] = buttons(fixture.nativeElement);
    dark.click();
    await fixture.whenStable();
    expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
    expect(localStorage.getItem(THEME_STORAGE_KEY)).toBe('dark');
    expect(localStorage.length).toBe(1);
    expect(dark.getAttribute('aria-pressed')).toBe('true');
    system.click();
    expect(document.documentElement.hasAttribute('data-theme')).toBe(false);
    expect(localStorage.length).toBe(0);
  });

  it('restores a stored choice', async () => {
    localStorage.setItem(THEME_STORAGE_KEY, 'light');
    const fixture = TestBed.createComponent(ThemeSwitch);
    await fixture.whenStable();
    expect(document.documentElement.getAttribute('data-theme')).toBe('light');
  });
});
