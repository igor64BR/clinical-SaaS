import { Injectable, signal } from '@angular/core';

export interface ConfirmOptions {
  /** Verb + object, e.g. "Desativar Unidade Centro?". Already translated. */
  title: string;
  /** What happens after confirming. */
  consequence: string;
  confirmLabel: string;
  cancelLabel: string;
}

/** Opens the single confirmation dialog hosted by AppConfirmDialogHost. */
@Injectable({ providedIn: 'root' })
export class ConfirmDialogService {
  private readonly current = signal<ConfirmOptions | null>(null);
  private pending: ((value: boolean) => void) | null = null;

  readonly request = this.current.asReadonly();

  confirm(options: ConfirmOptions): Promise<boolean> {
    this.resolve(false);
    this.current.set(options);
    return new Promise<boolean>((resolve) => {
      this.pending = resolve;
    });
  }

  resolve(value: boolean): void {
    const pending = this.pending;
    this.pending = null;
    this.current.set(null);
    pending?.(value);
  }
}
