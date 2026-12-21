## Why

Segunda metade da E5.2 (D-96). `add-iam-org-api` entregou login, tokens, `/me/context`, policies e CRUD de unidades no back. Sem tela, ninguem usa. Esta change entrega a porta de entrada do app: login, escolha de org, shell filtrado por permissao, troca de unidade e telas de unidades. Primeira jornada Playwright (D-94).

## What Changes

- Tela de login (W-IAM-03/04/05): e-mail e senha, erro generico, bloqueio por tentativas. Sem login social (D-95), sem "esqueci a senha" ativo (E5.7).
- Escolha de organizacao (W-IAM-12): lista de orgs do login; 1 org entra direto. Troca de org pelo menu do avatar.
- Shell unico (D-64, `docs/ux/arquitetura-informacao.md`): `ion-tabs` < 992 px (max 5 abas, excedente em "Mais"), `ion-split-pane` >= 992 px. Destinos = permissoes efetivas de `/me/context`. Cabecalho com org e unidade ativa; menu do avatar com Sair e Sair de todos.
- Troca de unidade (W-IAM-13): folha inferior no mobile, menu no desktop; mostra papel por unidade; reemite token; abas recalculadas.
- Destinos ainda nao construidos viram placeholder "em construcao" (rota real, permissao real). Paciente e super admin: shell com seus destinos, todos placeholder.
- Rotas lazy. Guards: `authGuard` (sessao), `orgGuard` (tenant escolhido), `permissionGuard` (permissao da rota). Diretiva estrutural `*hasPermission`. Sem permissao = sem link; rota digitada mostra tela 403.
- Sessao: access JWT so em memoria. Web: refresh no cookie httpOnly (proxy same-origin). Nativo: `X-Client: native` + refresh em secure storage do aparelho. Renovacao unica em 401, com fila (sem refresh concorrente).
- Telas de unidades (W-ORG-01, W-ORG-02 sem mapa): lista, criar, editar, inativar com confirmacao. So admin. Validacao espelha o back; erro por campo vindo do ProblemDetails.
- Todo HTTP pelo cliente gerado (`src/app/api/generated`). MSW com handlers tipados pelos tipos gerados, so em teste de componente e dev offline (D-94).
- Playwright: jornada admin = login > escolhe org > troca unidade > cria unidade > ve na lista > sair. Roda contra compose real (back + seed).

## Capabilities

### New Capabilities

- `app-shell`: login, sessao, escolha de org, troca de unidade, shell, guards, `*hasPermission`.
- `organization-units-ui`: telas de unidades do admin.

### Modified Capabilities

- `frontend-platform`: requirement novo de E2E Playwright e MSW tipado.

## Impact

- Requisitos: RF-IAM-02, RF-IAM-05, RF-IAM-06, RF-IAM-10 (mensagem), RF-IAM-12, RF-IAM-15, RF-ORG-02, RF-ORG-09 (telas), RNF-SEG-04 (front so esconde; servidor decide), mobile-first 360 px, a11y AA, RNF-DEV-06.
- Decisoes: D-64, D-85, D-91, D-92, D-94, D-95, D-96.
- Dependencias novas (dev): `@playwright/test`, `msw`. Runtime nativo: plugin de secure storage (decidir no Gate 1).
- Back: nenhuma mudanca esperada. Lacuna no contrato vira change propria ou ajuste minimo decidido no Gate 1.

## Fora de escopo

- Esqueci a senha, convite, confirmacao de e-mail (E5.7). MFA (change propria). Login social, biometria.
- Politicas da unidade (W-ORG-03/04), mapa/geolocalizacao no formulario, recebimento, marca.
- Central de notificacoes e configuracoes alem de Sair (placeholder no avatar).
- Build nativo na CI (D-69).
