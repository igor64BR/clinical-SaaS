import { Capacitor } from '@capacitor/core';
import { Filesystem } from '@capacitor/filesystem';
import { Share } from '@capacitor/share';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { saveFile } from './save-file';

vi.mock('@capacitor/filesystem', () => ({
  Directory: { Cache: 'CACHE' },
  Filesystem: { writeFile: vi.fn() },
}));
vi.mock('@capacitor/share', () => ({ Share: { share: vi.fn() } }));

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
    const write = vi
      .mocked(Filesystem.writeFile)
      .mockResolvedValue({ uri: 'file:///c/dados.json' });
    const share = vi.mocked(Share.share).mockResolvedValue({});
    await saveFile(new Blob(['{}']), 'dados.json');
    expect(write).toHaveBeenCalledWith(
      expect.objectContaining({ path: 'dados.json', data: btoa('{}') }),
    );
    expect(share).toHaveBeenCalledWith({ title: 'dados.json', files: ['file:///c/dados.json'] });
  });
});
