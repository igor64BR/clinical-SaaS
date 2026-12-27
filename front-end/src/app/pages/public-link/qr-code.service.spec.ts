import { matrixToSvg, publicPageUrl, qrFileName, QrCodeService } from './qr-code.service';

describe('publicPageUrl', () => {
  it('joins origin and lower-cased slug', () => {
    expect(publicPageUrl('https://app.exemplo.com.br/', 'Sorriso-Centro')).toBe(
      'https://app.exemplo.com.br/c/sorriso-centro',
    );
  });
});

describe('qrFileName', () => {
  it('uses the slug', () => {
    expect(qrFileName('sorriso', 'png')).toBe('qr-sorriso.png');
    expect(qrFileName('Sorriso Já', 'svg')).toBe('qr-sorriso-j.svg');
  });
});

describe('matrixToSvg', () => {
  it('draws dark modules inside the quiet zone', () => {
    const svg = matrixToSvg([
      [true, false],
      [false, true],
    ]);
    expect(svg).toContain('<svg');
    expect(svg).toContain('viewBox="0 0 10 10"');
    expect(svg).toContain('M4 4h1v1h-1z');
    expect(svg).toContain('M5 5h1v1h-1z');
  });
});

describe('QrCodeService', () => {
  const service = new QrCodeService();

  it('builds a real QR matrix for the link', async () => {
    const matrix = await service.matrix('https://app.exemplo.com.br/c/sorriso');
    expect(matrix.length).toBeGreaterThanOrEqual(21);
    expect(matrix[0][0]).toBe(true); // finder pattern
  });

  it('returns an SVG document', async () => {
    expect(await service.svg('x')).toMatch(/^<svg[^>]+xmlns/);
  });

  it('renders a PNG blob through canvas', async () => {
    const fillRect = vi.fn();
    const ctx = { fillRect, fillStyle: '' } as unknown as CanvasRenderingContext2D;
    const canvas = {
      width: 0,
      height: 0,
      getContext: () => ctx,
      toBlob: (cb: (b: Blob | null) => void, type: string) => cb(new Blob(['x'], { type })),
    } as unknown as HTMLCanvasElement;
    const doc = { createElement: () => canvas } as unknown as Document;
    const blob = await service.png('x', doc);
    expect(blob.type).toBe('image/png');
    expect(canvas.width).toBeGreaterThan(0);
    expect(fillRect).toHaveBeenCalled();
  });
});
