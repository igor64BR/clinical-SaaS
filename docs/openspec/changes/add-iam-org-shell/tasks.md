## 1. Base de sessao

- [ ] 1.1 Teste RED: `SessionStore` (login 1 org, varias orgs, logout limpa), refresh unico concorrente, 401 -> refresh -> repete, refresh falho -> login
- [ ] 1.2 `provideApiClient`, `SessionStore`, `RefreshTokenStore` web/nativo, initializer de boot
- [ ] 1.3 MSW: handlers tipados de auth, me e units; setup Vitest

## 2. Entrada

- [ ] 2.1 Teste RED + tela de login (W-IAM-03/04/05), i18n pt-BR, a11y
- [ ] 2.2 Teste RED + escolha de org (W-IAM-12), entrada direta com 1 org

## 3. Shell

- [ ] 3.1 Teste RED: `NAV_DESTINATIONS` filtrado por papel (secretario, clinico, admin, admin+clinico, paciente, super admin), corte em 4 + Mais
- [ ] 3.2 Shell responsivo (tabs / split-pane), cabecalho, menu do avatar (sair, sair de todos, trocar org)
- [ ] 3.3 Guards, `*hasPermission`, tela 403, placeholders
- [ ] 3.4 Teste RED + troca de unidade (W-IAM-13 folha / menu desktop)

## 4. Unidades

- [ ] 4.1 Teste RED: lista, vazio, criar, editar, erro por campo do ProblemDetails, inativar com confirmacao
- [ ] 4.2 Telas W-ORG-01/02

## 5. E2E e entrega

- [ ] 5.1 Playwright: jornada admin em 360 e 1280 contra compose + seed
- [ ] 5.2 Job E2E na CI (conforme Gate 1)
- [ ] 5.3 lint, test, build no host e no container; `openspec validate --all --strict`; textos revisados (humanizer)
- [ ] 5.4 Gate 2 com evidencia (capturas 360/1280, saida dos testes); PR; CI verde; merge; arquivar
