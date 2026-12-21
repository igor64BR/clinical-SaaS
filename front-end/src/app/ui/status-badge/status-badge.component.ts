import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  input,
  isDevMode,
} from '@angular/core';
import { AppIcon } from '../icon/icon.component';
import { StatusTone, TONE_ICON } from '../status-tone';

/** Status chip: tone + required text (never color alone); icon is mandatory for critical. */
@Component({
  selector: 'app-status-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AppIcon],
  styleUrl: './status-badge.component.scss',
  template: `
    <span class="badge" [class]="'badge badge--' + tone()">
      @if (showIcon()) {
        <app-icon [name]="icon()" />
      }
      <span>{{ label() }}</span>
    </span>
  `,
})
export class AppStatusBadge implements OnInit {
  readonly tone = input.required<StatusTone>();
  /** Visible text, already translated. Required. */
  readonly label = input.required<string>();
  /** Optional icon for non-critical tones. */
  readonly withIcon = input(false);

  protected readonly icon = computed(() => TONE_ICON[this.tone()]);
  protected readonly showIcon = computed(() => this.tone() === 'critical' || this.withIcon());

  ngOnInit(): void {
    if (isDevMode() && !this.label().trim()) {
      throw new Error('app-status-badge needs visible text: status is never color alone.');
    }
  }
}
