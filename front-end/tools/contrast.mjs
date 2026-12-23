// Computes WCAG 2.x contrast for the token pairs in src/theme and prints markdown tables.
// Usage: node tools/contrast.mjs   (exit code 1 when any pair is under its minimum)
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const read = (f) =>
  readFileSync(fileURLToPath(new URL(`../src/theme/${f}`, import.meta.url)), 'utf8');

function parseVars(css, selector) {
  const start = css.indexOf(`${selector} {`);
  const body = css.slice(start, css.indexOf('\n}', start));
  const vars = {};
  for (const m of body.matchAll(/(--[\w-]+):\s*(#[0-9a-f]{3,6})\s*;/gi)) vars[m[1]] = expand(m[2]);
  return vars;
}
const expand = (h) =>
  (h.length === 4 ? `#${[...h.slice(1)].map((c) => c + c).join('')}` : h).toUpperCase();

function luminance(hex) {
  const [r, g, b] = [1, 3, 5].map((i) => {
    const c = parseInt(hex.slice(i, i + 2), 16) / 255;
    return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
  });
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}
export function contrast(a, b) {
  const [hi, lo] = [luminance(a), luminance(b)].sort((x, y) => y - x);
  return (hi + 0.05) / (lo + 0.05);
}

const light = { white: '#FFFFFF', ...parseVars(read('tokens.css'), ':root') };
const dark = { ...light, ...parseVars(read('dark.css'), '.ion-palette-dark') };
const themes = [light, dark];
const c = (n) => `--app-color-${n}`;
const s = (k, p) => `--app-status-${k}-${p}`;

const pairs = [
  ['text / bg', c('text'), c('bg'), 4.5],
  ['text / surface', c('text'), c('surface'), 4.5],
  ['text-muted / bg', c('text-muted'), c('bg'), 4.5],
  ['text-muted / surface', c('text-muted'), c('surface'), 4.5],
  ['primary fill / bg (controle)', c('primary'), c('bg'), 3],
  ['accent / bg', c('accent'), c('bg'), 4.5],
  ['accent / surface', c('accent'), c('surface'), 4.5],
  ['focus / bg', c('focus'), c('bg'), 3],
  ['border-strong / bg', c('border-strong'), c('bg'), 3],
  ['border-strong / surface', c('border-strong'), c('surface'), 3],
  ['on-primary / primary', c('on-primary'), c('primary'), 4.5],
  ['on-primary-subtle / primary-subtle', c('on-primary-subtle'), c('primary-subtle'), 4.5],
  ['accent / primary-subtle', c('accent'), c('primary-subtle'), 4.5],
  ['outline texto / bg', c('outline-text'), c('bg'), 4.5],
  ['outline texto / surface', c('outline-text'), c('surface'), 4.5],
  ['outline texto / surface-raised', c('outline-text'), c('surface-raised'), 4.5],
  ['outline texto / hover', c('outline-text'), c('outline-hover-bg'), 4.5],
  ['outline borda / bg', c('outline-border'), c('bg'), 3],
  ['outline borda / surface', c('outline-border'), c('surface'), 3],
  ['outline borda / surface-raised', c('outline-border'), c('surface-raised'), 3],
  ['outline borda / hover', c('outline-border'), c('outline-hover-bg'), 3],
  ['foco / outline hover', c('focus'), c('outline-hover-bg'), 3],
  ['foco / surface-raised', c('focus'), c('surface-raised'), 3],
  ['branco / destructive', 'white', c('destructive'), 4.5],
  ...['critical', 'warning', 'success', 'info', 'neutral'].map((k) => [
    `${k} fg / bg`,
    s(k, 'fg'),
    s(k, 'bg'),
    4.5,
  ]),
  ...['critical', 'warning', 'success', 'info', 'neutral'].map((k) => [
    `${k} fg / page bg`,
    s(k, 'fg'),
    c('bg'),
    4.5,
  ]),
];

const fmt = (n) => n.toFixed(2).replace('.', ',');
let failed = 0;
const rows = pairs.map(([name, fg, bg, min]) => {
  const [l, d] = themes.map((t) => contrast(t[fg], t[bg]));
  if (l < min || d < min) failed++;
  return `| ${name} | ${fmt(l)} | ${fmt(d)} | ${fmt(min)} | ${l >= min && d >= min ? 'ok' : 'FALHA'} |`;
});
console.log('| Par | Claro | Escuro | Min | Resultado |\n| --- | ---: | ---: | ---: | --- |');
console.log(rows.join('\n'));
process.exit(failed ? 1 : 0);
