## Why

D-96: `add-notifications-api` (PR #70, ae86f67) entregou historico in-app, contador e hub SignalR. Sem tela, ninguem ve. Agenda da recepcao fica velha ate recarregar a pagina. Esta change fecha E5.7 no front.

## What Changes

- **Cliente SignalR** (`@microsoft/signalr`, dep nova): servico unico `RealtimeService` no shell. Conecta em `/hubs/notifications` com `accessTokenFactory` (token atual, renovado pelo refresh). `withAutomaticReconnect` (0, 2, 5, 10, 30 s) e depois tenta a cada 30 s enquanto app aberto. Token novo (troca de unidade, refresh com `uid` diferente) SHALL reconectar para entrar no grupo certo. Logout SHALL parar conexao. Estado exposto como signal (`connected|reconnecting|offline`).
- **Sino no shell** (cabecalho, 360 e 1280), so com `notifications.read`: icone Lucide `bell`, badge com nao lidas (`99+` acima de 99), `aria-label` com numero. Contador vem de `GET /api/notifications/unread-count` ao entrar, ao reconectar e a cada evento `notification`.
- **Central de notificacoes** (rota `/notificacoes`; sino abre): lista paginada (rolagem infinita, 20 por pagina), nao lida com marcador e peso maior, data relativa pt-BR. Toque marca lida (`POST {id}/read`) e abre destino quando houver (consulta). Acao "Marcar todas como lidas" (`read-all`). Estados: skeleton, vazio ("Nada por aqui"), erro com tentar de novo.
- **Evento `notification`**: incrementa badge, prepende na lista se aberta, toast curto com titulo (titulo ja sem dado clinico, RN-31).
- **Evento `agendaChanged`**: pagina Agenda e Minha agenda SHALL recarregar quando `unitId` = unidade ativa e `date` = dia mostrado. Debounce 500 ms (rajada vira 1 GET). Sem toast. Ao reconectar, agenda aberta recarrega (pode ter perdido evento).
- **Indicador offline**: sem conexao por > 10 s, aviso discreto no topo da agenda ("Atualizacao automatica pausada"). Some ao reconectar.
- **Ajuste back (nota da revisao):** hub so entra em `unit:{tid}:{uid}` se conta for equipe (tem permissao `appointments.read` de staff; paciente nao). Teste de integracao: paciente nao recebe `agendaChanged`. Grupo `account:*` segue para todos.
- Texto so em `pt-BR.json`. Cliente TS gerado, sem edicao a mao.
- Testes: Vitest (servico realtime com hub fake: reconexao, troca de token, debounce; sino; central) e E2E Playwright (secretaria A ve agenda atualizar quando outra sessao cria consulta; sino e marcar lida com `paciente@`/equipe do seed). Prints 360/1280 claro/escuro no Gate 2.

## Decisoes desta change

- Paciente sem `tid` (conta ainda nao vinculada por convite) nao conecta no hub e nao ve sino: API exige tenant. Entra com fluxo de convite.
- Sem Web Push / notificacao com app fechado (D-95).
- Sem preferencias por tipo (RF-NOT-03).

## Fora desta change

Push nativo/Web Push, preferencias, som, agrupamento por tipo, apagar notificacao, arquivar change `add-notifications-api` (faz junto no fechamento desta).

## Capabilities

### New Capabilities

- `notifications-ui`: sino, central, tempo real, reconexao.

### Modified Capabilities

- `scheduling-ui`: agenda recarrega sozinha em `agendaChanged`.
- `notifications`: grupo de unidade so para equipe.

## Impact

- Requisitos: RF-NOT-08, RF-NOT-12 (app aberto), RN-31.
- Decisoes: D-38, D-95, D-96.
- Depende de `add-notifications-api` (em main, ae86f67).
