# frontend-platform Specification

## Purpose

Base do front-end. App Angular standalone com Ionic e Capacitor para web, Android e iOS. Texto de UI via i18n, lint e testes na CI.

## Requirements

### Requirement: App unico web e nativo

O front SHALL ser um app Angular standalone com Ionic e Capacitor. Mesmo codigo MUST gerar web, Android e iOS (D-07).

#### Scenario: Build web

- **WHEN** `npm run build` roda
- **THEN** build sai sem erro em `dist/`

#### Scenario: Sync nativo

- **WHEN** `npx cap sync` roda apos build
- **THEN** projetos `android/` e `ios/` recebem os assets web

### Requirement: Texto de UI via i18n

Todo texto visivel ao usuario SHALL vir de arquivo de traducao. Idioma padrao MUST ser `pt-BR`.

#### Scenario: Pagina inicial

- **WHEN** app abre sem preferencia de idioma
- **THEN** titulo da pagina inicial vem de `pt-BR.json`

#### Scenario: Chave ausente

- **WHEN** template usa chave sem traducao
- **THEN** teste de i18n falha

### Requirement: Qualidade no front

Lint e testes MUST rodar na CI e bloquear merge.

#### Scenario: Erro de lint

- **WHEN** `npm run lint` acha erro
- **THEN** job `front-end` falha

#### Scenario: Lockfile desatualizado

- **WHEN** `npm ci` acha `package-lock.json` divergente
- **THEN** job `front-end` falha
