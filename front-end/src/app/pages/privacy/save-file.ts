import { Capacitor } from '@capacitor/core';
import { Directory, Filesystem } from '@capacitor/filesystem';
import { Share } from '@capacitor/share';

/**
 * Saves a downloaded blob. Web: browser download via an object URL.
 * Native (Capacitor): writes to the app cache and opens the share sheet, since the
 * WebView ignores `<a download>`.
 */
/** Native calls behind a seam, so tests spy on them instead of mocking the plugin modules. */
export const nativeFiles = {
  write: (path: string, data: string) =>
    Filesystem.writeFile({ path, data, directory: Directory.Cache }),
  share: (title: string, uri: string) => Share.share({ title, files: [uri] }),
};

export async function saveFile(blob: Blob, fileName: string): Promise<void> {
  if (Capacitor.isNativePlatform()) {
    const written = await nativeFiles.write(fileName, await toBase64(blob));
    await nativeFiles.share(fileName, written.uri);
    return;
  }
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  document.body.appendChild(link);
  link.click();
  link.remove();
  URL.revokeObjectURL(url);
}

function toBase64(blob: Blob): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(String(reader.result).split(',')[1] ?? '');
    reader.onerror = () => reject(reader.error);
    reader.readAsDataURL(blob);
  });
}
