/// <reference types="node" />
import { readdirSync, readFileSync, statSync } from 'node:fs';
import { join, relative } from 'node:path';

/**
 * Design-system guard: a card is always the floating card (surface-raised, radius lg,
 * --app-shadow-floating). A rounded box drawn with a 1 px grey border and no shadow is a
 * flat card and must not exist. Form controls keep their border; they are listed below.
 */
const APP = join(process.cwd(), 'src/app');

/** Selectors that are form controls or calendar grid cells, not cards. */
const CONTROLS =
  /(^|[\s,>])(input|select|textarea)\b|\.seg\b|\.segmented\b|\.face\b|\.contact\b|\.jump select|&__day\b/;
/** Field triggers and time chips: controls drawn as buttons. */
const ALLOWED = new Set([
  'pages/agenda/agenda-form.styles.scss :: button',
  'pages/agenda/slot-picker.component.ts :: button',
]);

const FLAT_BORDER = /border:\s*1px solid var\(--app-color-border(-strong)?\)/;
const CARD_RADIUS = /border-radius:\s*var\(--app-radius-(md|lg)\)/;

function files(dir: string): string[] {
  return readdirSync(dir).flatMap((name) => {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) return files(path);
    const isStyle = name.endsWith('.scss') || (name.endsWith('.ts') && !name.endsWith('.spec.ts'));
    return isStyle ? [path] : [];
  });
}

function flatCards(): string[] {
  const found: string[] = [];
  for (const file of files(APP)) {
    const css = readFileSync(file, 'utf8');
    for (const m of css.matchAll(/([^{}]*)\{([^{}]*)\}/g)) {
      const selector = m[1].trim().split('\n').pop()!.trim();
      const body = m[2];
      if (!FLAT_BORDER.test(body) || !CARD_RADIUS.test(body) || body.includes('box-shadow'))
        continue;
      const key = `${relative(APP, file)} :: ${selector}`;
      if (CONTROLS.test(selector) || ALLOWED.has(key)) continue;
      found.push(key);
    }
  }
  return found;
}

describe('design system: no flat card', () => {
  it('draws every card as the floating card, never border + grey fill', () => {
    expect(flatCards()).toEqual([]);
  });
});
