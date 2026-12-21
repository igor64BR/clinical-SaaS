import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  afterNextRender,
  input,
  output,
  viewChild,
} from '@angular/core';
import { ConfirmOptions } from './confirm-dialog.service';

/** Dialog body. Cancel comes first and takes the initial focus; the destructive action is never default. */
@Component({
  selector: 'app-confirm-dialog-content',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './confirm-dialog.component.scss',
  template: `
    <section class="dialog" aria-labelledby="confirm-title" aria-describedby="confirm-text">
      <h2 id="confirm-title" class="dialog__title">{{ options().title }}</h2>
      <p id="confirm-text" class="dialog__text">{{ options().consequence }}</p>
      <div class="dialog__actions">
        <button #cancel type="button" class="btn btn--cancel" (click)="decided.emit(false)">
          {{ options().cancelLabel }}
        </button>
        <button type="button" class="btn btn--confirm" (click)="decided.emit(true)">
          {{ options().confirmLabel }}
        </button>
      </div>
    </section>
  `,
})
export class AppConfirmDialogContent {
  readonly options = input.required<ConfirmOptions>();
  readonly decided = output<boolean>();

  private readonly cancel = viewChild.required<ElementRef<HTMLButtonElement>>('cancel');

  constructor() {
    afterNextRender(() => this.focusCancel());
  }

  focusCancel(): void {
    this.cancel().nativeElement.focus();
  }
}
