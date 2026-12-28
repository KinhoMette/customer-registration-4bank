import { Component, signal } from '@angular/core';

export type ThemeChoice = 'light' | 'dark' | 'system';

export const THEME_STORAGE_KEY = 'theme';

/** Reads the saved choice. Anything other than light or dark means system. */
export function readTheme(): ThemeChoice {
  try {
    const v = localStorage.getItem(THEME_STORAGE_KEY);
    return v === 'light' || v === 'dark' ? v : 'system';
  } catch {
    return 'system';
  }
}

/** Sets data-theme on the root element. With "system" the attribute is removed and CSS follows prefers-color-scheme. */
export function applyTheme(choice: ThemeChoice): void {
  const root = document.documentElement;
  if (choice === 'system') {
    root.removeAttribute('data-theme');
  } else {
    root.setAttribute('data-theme', choice);
  }
}

/** Light, dark, or system toggle. Stores only the theme value in localStorage. */
@Component({
  selector: 'app-theme-switch',
  styleUrl: './theme-switch.css',
  templateUrl: './theme-switch.html',
})
export class ThemeSwitch {
  protected readonly choices: { value: ThemeChoice; label: string }[] = [
    { value: 'light', label: 'Light' },
    { value: 'dark', label: 'Dark' },
    { value: 'system', label: 'System' },
  ];
  protected readonly current = signal<ThemeChoice>(readTheme());

  constructor() {
    applyTheme(this.current());
  }

  protected choose(choice: ThemeChoice): void {
    this.current.set(choice);
    applyTheme(choice);
    try {
      if (choice === 'system') {
        localStorage.removeItem(THEME_STORAGE_KEY);
      } else {
        localStorage.setItem(THEME_STORAGE_KEY, choice);
      }
    } catch {
      // Storage unavailable: the choice applies for this visit only.
    }
  }
}
