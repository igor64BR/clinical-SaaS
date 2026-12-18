/** Literal colors live only in src/theme (tokens); everything else consumes var(--app-*). */
const literalColorRules = {
  'color-no-hex': true,
  'color-named': 'never',
  'function-disallowed-list': [
    'rgb',
    'rgba',
    'hsl',
    'hsla',
    'hwb',
    'lab',
    'lch',
    'oklab',
    'oklch',
    'color',
  ],
};

export default {
  extends: ['stylelint-config-standard-scss'],
  rules: {
    ...literalColorRules,
    'selector-class-pattern': null,
    'custom-property-pattern': null,
    'scss/dollar-variable-pattern': null,
    'no-descending-specificity': null,
    'selector-type-no-unknown': [true, { ignore: ['custom-elements'] }],
    'declaration-no-important': true,
  },
  overrides: [
    {
      files: ['src/theme/**/*.css'],
      rules: {
        'color-no-hex': null,
        'color-named': null,
        'function-disallowed-list': null,
        'declaration-no-important': null,
      },
    },
  ],
  ignoreFiles: ['src/app/api/generated/**'],
};
