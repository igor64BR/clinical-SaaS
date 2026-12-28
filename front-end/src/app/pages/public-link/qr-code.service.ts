import { Injectable } from '@angular/core';

/** Square module matrix: `true` = dark. */
export type QrMatrix = boolean[][];

const QUIET_ZONE = 4;
const PNG_SCALE = 10;

/** Builds `qr-<slug>.<ext>`, safe for any file system. */
export function qrFileName(slug: string, extension: 'png' | 'svg'): string {
  const safe = slug
    .toLowerCase()
    .replace(/[^a-z0-9-]+/g, '-')
    .replace(/^-+|-+$/g, '');
  return `qr-${safe || 'pagina'}.${extension}`;
}

/** Full public URL of the organization page: `<origin>/c/<slug>` (slug in lower case). */
export function publicPageUrl(origin: string, slug: string): string {
  return `${origin.replace(/\/+$/, '')}/c/${encodeURIComponent(slug.trim().toLowerCase())}`;
}

/** Standalone SVG, one path, black on white, 4-module quiet zone. */
export function matrixToSvg(matrix: QrMatrix): string {
  const size = matrix.length + QUIET_ZONE * 2;
  const path = matrix
    .flatMap((cells, row) =>
      cells.map((dark, col) => (dark ? `M${col + QUIET_ZONE} ${row + QUIET_ZONE}h1v1h-1z` : '')),
    )
    .join('');
  // Pure black on white on purpose, outside the theme tokens: scanners need maximum contrast.
  return (
    `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${size} ${size}" shape-rendering="crispEdges">` +
    `<rect width="${size}" height="${size}" fill="#fff"/><path d="${path}" fill="#000"/></svg>`
  );
}

/**
 * QR code generation fully on the client. `qrcode-generator` is loaded with a dynamic
 * `import()`, so it lands only in the admin chunk (design: Admin: Página pública).
 */
@Injectable({ providedIn: 'root' })
export class QrCodeService {
  async matrix(text: string): Promise<QrMatrix> {
    const { default: qrcode } = await import('qrcode-generator');
    const qr = qrcode(0, 'M');
    qr.addData(text, 'Byte');
    qr.make();
    const size = qr.getModuleCount();
    return Array.from({ length: size }, (_, row) =>
      Array.from({ length: size }, (_, col) => qr.isDark(row, col)),
    );
  }

  async svg(text: string): Promise<string> {
    return matrixToSvg(await this.matrix(text));
  }

  async png(text: string, doc: Document = document): Promise<Blob> {
    const matrix = await this.matrix(text);
    const size = (matrix.length + QUIET_ZONE * 2) * PNG_SCALE;
    const canvas = doc.createElement('canvas');
    canvas.width = size;
    canvas.height = size;
    const ctx = canvas.getContext('2d');
    if (!ctx) throw new Error('canvas-unavailable');
    ctx.fillStyle = '#fff';
    ctx.fillRect(0, 0, size, size);
    ctx.fillStyle = '#000';
    matrix.forEach((cells, row) =>
      cells.forEach((dark, col) => {
        if (dark) {
          ctx.fillRect(
            (col + QUIET_ZONE) * PNG_SCALE,
            (row + QUIET_ZONE) * PNG_SCALE,
            PNG_SCALE,
            PNG_SCALE,
          );
        }
      }),
    );
    return new Promise((resolve, reject) =>
      canvas.toBlob(
        (blob) => (blob ? resolve(blob) : reject(new Error('png-failed'))),
        'image/png',
      ),
    );
  }
}
