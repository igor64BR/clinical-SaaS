## Why

Sem front-end nao ha onde implementar tela. Etapa 3 pede esqueleto cru do app web + Android + iOS. Decisoes D-07, D-31, D-51, D-52, D-54, D-55, D-59.

## What Changes

- Cria `front-end/` com Angular 22 (standalone, signals, zoneless), Ionic 9, Capacitor 9. Ultima estavel no scaffold. `package-lock.json` commitado.
- `.nvmrc` da raiz (Node 26) vale para o front.
- Shell Ionic minimo: `ion-app` + roteamento lazy + uma pagina inicial. Sem layout final (etapa 4).
- i18n com Transloco. Idioma padrao `pt-BR`. Textos em `src/assets/i18n/pt-BR.json`. Nenhum texto de UI fixo no template.
- Capacitor configurado. Plataformas `android/` e `ios/` adicionadas e commitadas.
- Lint: angular-eslint. Teste: Vitest (builder padrao do Angular).
- Cliente da API: so `environment.apiBaseUrl` apontando `/api/v1`. Geracao do cliente TS pelo OpenAPI fica para a etapa 5 (primeiro endpoint real).
- CI: job `front-end` (npm ci, lint, test, build). Check entra na branch protection.
- AGENTS.md ganha comandos de front-end.

## Capabilities

### New Capabilities

- `frontend-platform`: estrutura do app, i18n, build web e nativo, regras de lint e teste.

### Modified Capabilities

Nenhuma.

## Impact

- Requisitos: RNF-ARQ-07, RNF-DEV-02 (lado npm), RNF-DEV-07 (parcial), RNF-DEV-10 (preparo; build nativo na CI na etapa 4).
- Dependencias novas: Angular, Ionic, Capacitor (core, cli, android, ios), Transloco, angular-eslint, Vitest.

## Fora de escopo

- Design system, telas, navegacao final, PWA, push: etapa 4.
- Cliente TS gerado do OpenAPI: etapa 5.
- Build nativo Android/iOS na CI: etapa 4.
- Compose: change seguinte.
