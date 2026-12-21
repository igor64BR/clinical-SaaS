import { TestBed } from '@angular/core/testing';
import { ConfirmDialogService } from './confirm-dialog.service';

describe('ConfirmDialogService', () => {
  it('opens with the options and resolves true on confirm', async () => {
    const service = TestBed.inject(ConfirmDialogService);
    const result = service.confirm({
      title: 'Desativar Unidade Centro?',
      consequence: 'A unidade some da agenda.',
      confirmLabel: 'Desativar',
      cancelLabel: 'Cancelar',
    });
    expect(service.request()?.title).toBe('Desativar Unidade Centro?');
    service.resolve(true);
    expect(await result).toBe(true);
    expect(service.request()).toBeNull();
  });

  it('resolves false on cancel', async () => {
    const service = TestBed.inject(ConfirmDialogService);
    const result = service.confirm({
      title: 't',
      consequence: 'c',
      confirmLabel: 'ok',
      cancelLabel: 'no',
    });
    service.resolve(false);
    expect(await result).toBe(false);
  });

  it('cancels the pending request when a new one arrives', async () => {
    const service = TestBed.inject(ConfirmDialogService);
    const opts = { title: 't', consequence: 'c', confirmLabel: 'ok', cancelLabel: 'no' };
    const first = service.confirm(opts);
    void service.confirm(opts);
    expect(await first).toBe(false);
  });
});
