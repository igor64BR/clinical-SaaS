import { Capacitor } from '@capacitor/core';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { nativeFiles, saveFile } from './save-file';

describe('saveFile', () => {
  afterEach(() => vi.restoreAllMocks());

  it('downloads through an anchor on the web', async () => {
    vi.spyOn(Capacitor, 'isNativePlatform').mockReturnValue(false);
    URL.createObjectURL = vi.fn(() => 'blob:x');
    URL.revokeObjectURL = vi.fn();
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockReturnValue(undefined);
    await saveFile(new Blob(['{}']), 'dados.json');
    expect(click).toHaveBeenCalled();
    expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:x');
  });

  it('writes to cache and shares on native', async () => {
    vi.spyOn(Capacitor, 'isNativePlatform').mockReturnValue(true);
    const write = vi.spyOn(nativeFiles, 'write').mockResolvedValue({ uri: 'file:///c/dados.json' });
    const share = vi.spyOn(nativeFiles, 'share').mockResolvedValue({});
    await saveFile(new Blob(['{}']), 'dados.json');
    expect(write).toHaveBeenCalledWith('dados.json', btoa('{}'));
    expect(share).toHaveBeenCalledWith('dados.json', 'file:///c/dados.json');
  });
});
