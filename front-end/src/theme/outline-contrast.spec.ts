/// <reference types="node" />
import { readFileSync } from 'node:fs';

const read = (file: string) => readFileSync(`${process.cwd()}/src/theme/${file}`, 'utf8');
const dark = read('dark.css');
const light = read('tokens.css');

/** Reads `--name: #hex` pairs from the block opened by `selector`. */
function vars(css: string, selector: string): Record<string, string> {
  const start = css.indexOf(`${selector} {`);
  const body = css.slice(start, css.indexOf('\n}', start));
  const out: Record<string, string> = {};
  for (const m of body.matchAll(/(--[\w-]+):\s*(#[0-9a-f]{3,6}|[0-9.]+)\s*;/gi))
    out[m[1]] = m[2].startsWith('#') ? expand(m[2]) : m[2];
  return out;
}
const expand = (hex: string) =>
  (hex.length === 4 ? `#${[...hex.slice(1)].map((c) => c + c).join('')}` : hex).toUpperCase();

function luminance(hex: string): number {
  const [r, g, b] = [1, 3, 5].map((i) => {
    const c = parseInt(hex.slice(i, i + 2), 16) / 255;
    return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
  });
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}
function contrast(a: string, b: string): number {
  const [hi, lo] = [luminance(a), luminance(b)].sort((x, y) => y - x);
  return (hi + 0.05) / (lo + 0.05);
}

/** Colour of `fg` painted at `alpha` over `bg` (how Ionic dims a disabled button). */
function blend(fg: string, bg: string, alpha: number): string {
  const ch = (i: number) => {
    const f = parseInt(fg.slice(i, i + 2), 16);
    const b = parseInt(bg.slice(i, i + 2), 16);
    return Math.round(f * alpha + b * (1 - alpha))
      .toString(16)
      .padStart(2, '0');
  };
  return `#${ch(1)}${ch(3)}${ch(5)}`.toUpperCase();
}

const lightVars = vars(light, ':root');
const darkVars = { ...lightVars, ...vars(dark, '.ion-palette-dark') };

describe.each([
  ['light', lightVars],
  ['dark', darkVars],
])('outline button tokens (%s)', (_name, theme) => {
  const text = theme['--app-color-outline-text'];
  const border = theme['--app-color-outline-border'];
  const hover = theme['--app-color-outline-hover-bg'];
  const grounds = ['--app-color-bg', '--app-color-surface', '--app-color-surface-raised'];

  it('defines the outline tokens', () => {
    expect([text, border, hover]).not.toContain(undefined);
  });

  it.each(grounds)('text reaches 4.5:1 on %s', (ground) => {
    expect(contrast(text, theme[ground])).toBeGreaterThanOrEqual(4.5);
  });

  it.each(grounds)('border reaches 3:1 on %s', (ground) => {
    expect(contrast(border, theme[ground])).toBeGreaterThanOrEqual(3);
  });

  it('keeps text at 4.5:1 and border at 3:1 over the hover fill', () => {
    expect(contrast(text, hover)).toBeGreaterThanOrEqual(4.5);
    expect(contrast(border, hover)).toBeGreaterThanOrEqual(3);
  });

  describe('focus ring', () => {
    const ring = theme['--app-color-focus'];
    it.each([...grounds, '--app-color-outline-hover-bg'])('reaches 3:1 on %s', (ground) => {
      expect(contrast(ring, theme[ground])).toBeGreaterThanOrEqual(3);
    });

    it('is not just the hover fill: the ring colour differs from the fill', () => {
      expect(ring).not.toBe(hover);
    });
  });

  describe('disabled', () => {
    const opacity = Number(theme['--app-outline-disabled-opacity']);
    it('defines an opacity that dims but keeps the same token colours', () => {
      expect(opacity).toBeGreaterThan(0.4);
      expect(opacity).toBeLessThan(1);
    });

    it.each(grounds)('dimmed text stays at 3:1 on %s', (ground) => {
      expect(contrast(blend(text, theme[ground], opacity), theme[ground])).toBeGreaterThanOrEqual(
        3,
      );
    });

    it.each(grounds)('dimmed border stays visible (1.5:1) on %s', (ground) => {
      expect(contrast(blend(border, theme[ground], opacity), theme[ground])).toBeGreaterThanOrEqual(
        1.5,
      );
    });
  });
});

describe('dark outline is brighter than the previous accent (regression of the faded look)', () => {
  it('uses a lighter text than the accent token', () => {
    expect(luminance(darkVars['--app-color-outline-text'] ?? '#000000')).toBeGreaterThan(
      luminance(darkVars['--app-color-accent']),
    );
  });
});
