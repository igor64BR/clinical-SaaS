import { provideHttpClient } from '@angular/common/http';
import { ApplicationConfig, isDevMode, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { provideIonicAngular } from '@ionic/angular/provide';
import { provideTransloco } from '@jsverse/transloco';
import { routes } from './app.routes';
import { isAndroid } from './core/platform';
import { provideApiClient, provideSessionRestore } from './core/session/api-client';
import { TranslocoHttpLoader } from './i18n/transloco-loader';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideIonicAngular({ mode: 'ios', swipeBackEnabled: !isAndroid() }),
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(),
    provideApiClient(),
    provideSessionRestore(),
    provideTransloco({
      config: {
        availableLangs: ['pt-BR'],
        defaultLang: 'pt-BR',
        fallbackLang: 'pt-BR',
        reRenderOnLangChange: true,
        prodMode: !isDevMode(),
      },
      loader: TranslocoHttpLoader,
    }),
  ],
};
