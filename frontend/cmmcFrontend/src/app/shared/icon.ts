import { Component, computed, input } from '@angular/core';

export type IconName =
  | 'activity'
  | 'arrow-left'
  | 'arrow-right'
  | 'arrow-up-right'
  | 'bell'
  | 'book'
  | 'chevron-right'
  | 'circle-check'
  | 'clock'
  | 'database'
  | 'device-desktop'
  | 'home'
  | 'layout-sidebar-left-collapse'
  | 'layout-sidebar-left-expand'
  | 'menu-2'
  | 'moon'
  | 'refresh'
  | 'server'
  | 'settings'
  | 'stack-2'
  | 'sun'
  | 'wifi-off'
  | 'x';

@Component({
  selector: 'app-icon',
  template: '<span class="tabler-icon" aria-hidden="true" [style.--icon-image]="image()"></span>',
  styles: [':host { display: inline-flex; flex: none; }'],
})
export class Icon {
  readonly name = input.required<IconName>();
  protected readonly image = computed(() => 'url(/icons/' + this.name() + '.svg)');
}
