import { TranslocoTestingModule, TranslocoTestingOptions } from '@jsverse/transloco';
import ptBR from '../../../public/i18n/pt-BR.json';

/** Transloco for unit tests: real pt-BR dictionary, throws on missing keys. */
export function translocoTesting(options: TranslocoTestingOptions = {}) {
  return TranslocoTestingModule.forRoot({
    langs: { 'pt-BR': ptBR },
    translocoConfig: {
      availableLangs: ['pt-BR'],
      defaultLang: 'pt-BR',
      missingHandler: { logMissingKey: false },
    },
    preloadLangs: true,
    ...options,
  });
}
