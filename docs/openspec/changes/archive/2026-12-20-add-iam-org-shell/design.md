## Context

Front tem so `home`, Transloco, Ionic 9 standalone e cliente gerado (`@hey-api/openapi-ts`, fetch). Back expoe `/api/auth/*`, `/api/me/*`, `/api/units*` com policy por permissao. Access 15 min, refresh rotativo com reuso detectado (corrida = reuso = familia revogada).

## Goals / Non-Goals

**Goals:** entrar, escolher org, navegar no shell filtrado, trocar unidade, gerir unidades, sair. Uma jornada E2E real.

**Non-Goals:** fluxos de e-mail, MFA, telas de negocio alem de unidades.

## Decisions

1. **Estado de sessao em signals.** `SessionStore` (service root): `accessToken` (memoria), `context` (`/me/context`), `organizations`. Derivados: `permissions` (Set), `activeUnit`, `isAuthenticated`. Nada de token em `localStorage`.
2. **Cliente gerado configurado uma vez.** `provideApiClient()` seta `baseUrl` relativo (`/api` via proxy), `credentials: 'same-origin'` e `auth` lendo o signal. Em 401 chama `refresh` uma vez; refresh em andamento e uma Promise compartilhada (evita disparar reuso detectado no back). Refresh falho = limpa sessao e vai ao login com `returnUrl`.
3. **Web x nativo.** `RefreshTokenStore` com duas implementacoes: web (no-op, cookie faz tudo) e nativa (secure storage + cabecalho `X-Client: native`). Escolha por `Capacitor.isNativePlatform()` no provider.
4. **Boot.** `provideAppInitializer`: tenta `refresh` silencioso; sucesso carrega `/me/context`. Sem tela de login piscando para quem ja tem sessao.
5. **Rotas.** `/entrar`, `/organizacao`, `/app/**` (shell). Filhos do shell lazy por destino, com `data.permission`. Guards funcionais: `authGuard`, `orgGuard` (token com `tid`), `permissionGuard` (le `data.permission`). Destino inicial = primeira aba visivel do papel.
6. **Catalogo de destinos no front.** `NAV_DESTINATIONS`: id, rota, chave i18n, icone, permissao, ordem por papel (tabela de `arquitetura-informacao.md`). Shell filtra por permissao e corta em 4 abas + "Mais" (< 992 px). Permissao inexistente no back = destino escondido ate a change do modulo (front nao inventa permissao). Paciente e super admin dependem do que `/me/context` informa (ver Open Questions).
7. **`*hasPermission`.** Diretiva estrutural standalone com `effect` sobre o signal de permissoes; aceita string ou lista (OR).
8. **Unidades.** Lista (`ion-list`, estado vazio, inativas marcadas), formulario reativo tipado com validadores espelhando o back (UF fixa, E.164, fuso IANA via `Intl.supportedValuesOf('timeZone')`). 400 do ProblemDetails mapeado por campo. Inativar com `ion-alert` de confirmacao.
9. **MSW.** Handlers em `src/testing/msw/` tipados com `types.gen.ts`. Vitest usa `msw/node`. Dev offline opcional por configuracao propria; worker nunca no build de producao.
10. **Playwright.** `front-end/e2e/`, `baseURL` do front no compose. Pre-requisito: `docker compose up` + `migrate` + `seed`. Chromium, viewports 360 e 1280, trace em falha.

## Risks / Trade-offs

- [Access em memoria some no F5] -> refresh silencioso no boot.
- [Plugin de secure storage de terceiros] -> isolado atras de `RefreshTokenStore`; troca barata. Sem teste nativo na CI (D-69).
- [E2E lento ou fragil na CI] -> 1 jornada so, seletores por role/label, trace em falha.

## Decisoes do Gate 1 (Igor, 2026-12-02)

1. Secure storage nativo: so interface `RefreshTokenStore` agora. Web = cookie httpOnly. Nativo = memoria (restart pede login). Plugin entra com 1o build nativo (D-69).
2. Paciente x equipe: change propria no back antes desta (`add-me-account-kind`, PR #12). Front usa `/me/context.accountKind` (`patient|team|platform`).
3. Playwright na CI ja nesta change: job E2E sobe compose + migrate + seed.

## Decisoes de implementacao

- Destino com permissao real no back (`units.manage` -> Unidades) = visibilidade so pela permissao. Destino de modulo ainda nao construido = placeholder visivel por perfil (`accountKind` + `roles` da unidade ativa). Back so tem 3 permissoes; front nao inventa permissao. Quando modulo chegar, destino ganha `permission`.
- Ionic importado so por entrada granular (`@ionic/angular/<entrada>`). Raiz `@ionic/angular` puxa todos os componentes para o bundle inicial (1,09 MB -> 608 kB).
- Gap: `/me/context` traz papel so da unidade ativa. Troca de unidade mostra unidades; papel por unidade fica para change de equipe.
