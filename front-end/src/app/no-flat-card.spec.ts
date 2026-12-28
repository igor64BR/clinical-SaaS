/// <reference types="node" />
import { readdirSync, readFileSync, statSync } from 'node:fs';
import { join, relative } from 'node:path';

/**
 * Design-system guard: a card is always the floating card (surface-raised, radius lg,
 * --app-shadow-floating). A rounded box drawn with a 1 px grey border and no shadow is a
 * flat card and must not exist. Form controls keep their border.
 *
 * Heuristic: a rule (nested SCSS included) with `border: 1px solid var(--app-color-border*)`
 * and `border-radius: var(--app-radius-md|lg)` but no `box-shadow`. Other spellings
 * (border-width, literal radius) are not caught; review still applies.
 */
const APP = join(process.cwd(), 'src/app');

/** Controls drawn with a border, named per file so a card never hides behind a generic regex. */
const CONTROLS = new Set([
  'pages/agenda/agenda-form.styles.scss :: button',
  'pages/agenda/agenda-form.styles.scss :: textarea',
  'pages/agenda/agenda-month.styles.scss :: &__day',
  'pages/agenda/agenda.page.scss :: .today',
  "pages/agenda/expediente.page.scss :: input[type='text']",
  'pages/agenda/agenda.page.scss :: &__day',
  'pages/agenda/slot-picker.component.ts :: button',
  'pages/dentistry/odontogram-list.component.scss :: .jump select',
  'pages/dentistry/odontogram.page.scss :: .segmented',
  'pages/dentistry/tooth-sheet.component.scss :: .face',
  'pages/dentistry/tooth-sheet.component.scss :: select',
  'pages/dentistry/void-entry-dialog.component.scss :: textarea',
  'pages/indicators/indicators.page.ts :: .native',
  'pages/public-link/public-link.page.ts :: .link',
  'pages/public-organization/public-organization.page.scss :: .contact',
  'pages/units/unit-policy.page.ts :: .unit-select select',
  'ui/segmented/segmented.component.scss :: .seg',
  'ui/time-input/time-input.component.ts :: input',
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

interface Rule {
  selector: string;
  body: string;
}

/** Each rule's selector with only its own declarations (nested blocks left out). */
function rules(css: string): Rule[] {
  const out: Rule[] = [];
  const stack: Rule[] = [];
  let text = '';
  for (const ch of css) {
    if (ch === '{') {
      const parts = text.split(/[\n;]/);
      if (stack.length) stack[stack.length - 1].body += parts.slice(0, -1).join(';') + ';';
      stack.push({ selector: parts[parts.length - 1].trim(), body: '' });
      text = '';
    } else if (ch === '}') {
      const rule = stack.pop();
      if (rule) out.push({ selector: rule.selector, body: rule.body + text });
      text = '';
    } else text += ch;
  }
  return out;
}

function flatCards(): string[] {
  const found: string[] = [];
  for (const file of files(APP)) {
    for (const { selector, body } of rules(readFileSync(file, 'utf8'))) {
      if (!FLAT_BORDER.test(body) || !CARD_RADIUS.test(body) || body.includes('box-shadow'))
        continue;
      const key = `${relative(APP, file)} :: ${selector}`;
      if (!CONTROLS.has(key)) found.push(key);
    }
  }
  return found;
}

describe('design system: no flat card', () => {
  it('draws every card as the floating card, never border + grey fill', () => {
    expect(flatCards()).toEqual([]);
  });
});
