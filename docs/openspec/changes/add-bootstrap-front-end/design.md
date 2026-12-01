## Context

Back-end pronto (`backend-platform`). Front vazio. Mobile-first 360 px (regra do repo), mas layout real e etapa 4.

## Decisions

- Zoneless (padrao do Angular 22). Se Ionic quebrar sem zone.js: liga `provideZoneChangeDetection` e registra na PR.
- i18n runtime com Transloco, nao `@angular/localize`. Motivo: um build so para web e Capacitor; troca de idioma sem rebuild. pt-BR padrao (D-31).
- Codigo, nomes e testes en-US (D-59). Texto de UI so em JSON de i18n, pt-BR.
- `android/` e `ios/` versionados (padrao Capacitor). Builds nativos ignorados via `.gitignore` gerado.
- `ionic.config.json` presente para `ionic cap run -l` (D-55). CLI `@ionic/cli` nao vira dependencia: roda via `npx`.
- `ng serve` com `--host 0.0.0.0` vira script `start:container` para a change do compose.
- Proxy de dev `/api` -> `http://localhost:5080` em `proxy.conf.json`; compose sobrescreve alvo depois.

## Risks / Trade-offs

- `ios/` nao compila em Linux. Aceito: CI nativa e etapa 4 (macOS runner).
- Angular 22 recem-lancado: incompatibilidade de lib pode aparecer. Mitigacao: lockfile e build na CI.
