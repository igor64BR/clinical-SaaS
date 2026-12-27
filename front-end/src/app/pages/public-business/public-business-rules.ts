import qrcode from 'qrcode-generator';
import type { PublicUnitResponse } from '../../api/generated/types.gen';
import { applyMask } from '../../ui/mask/mask';

/** Public page path; short on purpose so the QR stays small. */
export const publicPath = (slug: string): string => `/c/${encodeURIComponent(slug)}`;

export const publicUrl = (origin: string, slug: string): string =>
  `${origin.replace(/\/+$/, '')}${publicPath(slug)}`;

/** Street, number, complement - district, city/UF, CEP. */
export function formatAddress(unit: PublicUnitResponse): string {
  const street = [unit.street, unit.number, unit.complement?.trim()].filter(Boolean).join(', ');
  return `${street} - ${unit.district}, ${unit.city}/${unit.state}, CEP ${applyMask('cep', unit.cep)}`;
}

/** Digits with country code; national numbers (10/11 digits, no "+") get 55. */
export function internationalDigits(phone: string): string {
  const digits = phone.replace(/\D/g, '');
  const national = !phone.trim().startsWith('+') && (digits.length === 10 || digits.length === 11);
  return national ? `55${digits}` : digits;
}

export function formatPhone(phone: string): string {
  const digits = internationalDigits(phone);
  return digits.startsWith('55') && (digits.length === 12 || digits.length === 13)
    ? applyMask('phone', digits.slice(2))
    : phone;
}

export const telLink = (phone: string): string => `tel:+${internationalDigits(phone)}`;

/** wa.me without prefilled text. */
export const whatsAppLink = (phone: string): string =>
  `https://wa.me/${internationalDigits(phone)}`;

export const toMinutes = (value: number | string): number => Number(value);

/** QR matrix for a text; error correction M (survives print smudges). */
export function qrMatrix(text: string): boolean[][] {
  const qr = qrcode(0, 'M');
  qr.addData(text);
  qr.make();
  const size = qr.getModuleCount();
  return Array.from({ length: size }, (_, row) =>
    Array.from({ length: size }, (_, col) => qr.isDark(row, col)),
  );
}

const QUIET_ZONE = 4;

/** Standalone SVG, one path, black on white, 4-module quiet zone. */
export function qrSvg(matrix: boolean[][]): string {
  const size = matrix.length + QUIET_ZONE * 2;
  const path = matrix
    .flatMap((cells, row) =>
      cells.map((dark, col) => (dark ? `M${col + QUIET_ZONE} ${row + QUIET_ZONE}h1v1h-1z` : '')),
    )
    .join('');
  return (
    `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${size} ${size}" shape-rendering="crispEdges">` +
    `<rect width="${size}" height="${size}" fill="#fff"/><path d="${path}" fill="#000"/></svg>`
  );
}

/** Draws the matrix on a canvas, `scale` pixels per module. */
export function drawQr(canvas: HTMLCanvasElement, matrix: boolean[][], scale = 10): void {
  const size = (matrix.length + QUIET_ZONE * 2) * scale;
  canvas.width = size;
  canvas.height = size;
  const ctx = canvas.getContext('2d');
  if (!ctx) return;
  ctx.fillStyle = '#fff';
  ctx.fillRect(0, 0, size, size);
  ctx.fillStyle = '#000';
  matrix.forEach((cells, row) =>
    cells.forEach((dark, col) => {
      if (dark) ctx.fillRect((col + QUIET_ZONE) * scale, (row + QUIET_ZONE) * scale, scale, scale);
    }),
  );
}
