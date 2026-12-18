import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { LucideDynamicIcon } from '@lucide/angular';
import { ICONS, IconName } from './icons';

/** Lucide wrapper: 1.5 stroke, 20 or 24 px, decorative unless it has a label. */
@Component({
  selector: 'app-icon',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [LucideDynamicIcon],
  host: {
    '[attr.aria-hidden]': 'label() ? null : "true"',
    '[attr.role]': 'label() ? "img" : null',
    '[attr.aria-label]': 'label() || null',
    style: 'display: inline-flex; flex: none;',
  },
  template: `<svg
    [lucideIcon]="icon()"
    [size]="size()"
    [strokeWidth]="1.5"
    aria-hidden="true"
  ></svg>`,
})
export class AppIcon {
  readonly name = input.required<IconName>();
  readonly size = input<20 | 24>(20);
  /** Accessible name. Leave empty for decorative icons. */
  readonly label = input<string>('');

  protected readonly icon = computed(() => ICONS[this.name()]);
}
