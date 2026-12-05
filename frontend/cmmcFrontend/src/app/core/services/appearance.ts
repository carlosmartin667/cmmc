import { DOCUMENT } from '@angular/common';
import { afterNextRender, computed, effect, inject, Injectable, signal } from '@angular/core';

export type Theme = 'system' | 'light' | 'dark';

@Injectable({ providedIn: 'root' })
export class Appearance {
  private readonly browser = inject(DOCUMENT).defaultView;
  private readonly media = signal(false);
  private readonly ready = signal(false);
  readonly theme = signal<Theme>('system');
  readonly collapsed = signal(false);
  readonly dark = computed(() => this.theme() === 'dark' || (this.theme() === 'system' && this.media()));

  constructor() {
    afterNextRender(() => {
      const browser = this.browser;
      if (!browser) return;

      const selected = this.read('cmmc.theme');
      if (selected === 'light' || selected === 'dark') this.theme.set(selected);
      this.collapsed.set(this.read('cmmc.sidebar') === 'collapsed');

      const scheme = browser.matchMedia?.('(prefers-color-scheme: dark)');
      if (scheme) {
        this.media.set(scheme.matches);
        scheme.addEventListener('change', (event) => this.media.set(event.matches));
      }
      this.ready.set(true);
    });

    effect(() => {
      if (!this.ready()) return;

      const theme = this.theme();
      const root = this.browser?.document.documentElement;
      if (root) {
        root.dataset['bsTheme'] = this.dark() ? 'dark' : 'light';
      }
      this.write('cmmc.theme', theme);
      this.write('cmmc.sidebar', this.collapsed() ? 'collapsed' : 'expanded');
    });
  }

  private read(key: string): string | null {
    try {
      return this.browser?.localStorage.getItem(key) ?? null;
    } catch {
      return null;
    }
  }

  private write(key: string, value: string): void {
    try {
      this.browser?.localStorage.setItem(key, value);
    } catch {
      // Las preferencias siguen disponibles durante la sesión.
    }
  }
}
