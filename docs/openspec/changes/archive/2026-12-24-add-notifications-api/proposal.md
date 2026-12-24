> Gate 1 aprovado. Implementada.

## Why

D-93: depois de Financeiro vem Notificacoes. D-95 corta a etapa 5 para e-mail (Mailpit em dev, ACS depois, D-39) + tempo real por SignalR (D-38, app aberto). Modulo `Notifications` hoje e so esqueleto. Nao existe outbox, job em background nem envio de e-mail no back. Fatia inteira passa de ~1500 linhas, entao quebra (D-96):

1. `add-notifications-api` (esta): outbox, dispatcher, porta de e-mail + adaptador SMTP, eventos de consulta e pagamento, lembretes 24 h/2 h, historico in-app, hub SignalR.
2. `add-notifications-ui`: cliente SignalR, sino com contador no shell, central de notificacoes, toast, agenda atualiza sozinha.

## What Changes

- Schema `notifications` com RLS ENABLE + FORCE em toda tabela: `outbox_messages` e `user_notifications`. Migration + bundle no `migrate`.
- **Outbox transacional (RNF-ARQ-03):** contrato `INotificationOutbox` em `Notifications.Contracts`. Modulo de origem enfileira na MESMA transacao da mudanca (conexao/transacao compartilhada via `DbTransaction`). Mensagem tem `type`, `deliver_after`, `dedup_key` e payload so com ids (nunca texto clinico).
- **Dispatcher (RNF-ARQ-08):** `BackgroundService` no monolito. Recomendado: funcao `notifications.due_tenants()` SECURITY DEFINER (via migration) devolve tenants com mensagem vencida; dispatcher processa cada tenant com `app.tenant_id` setado como `clinical_app`, `FOR UPDATE SKIP LOCKED`, retry exponencial ate 5 tentativas, depois `dead`. Alternativa rejeitada: dar BYPASSRLS de escrita a um role novo (aumenta superficie).
- **Porta de e-mail (RNF-ARQ-04):** `IEmailSender` + adaptador SMTP (MailKit) apontando para Mailpit em dev. ACS fica para change de infra. Templates em codigo, pt-BR, HTML + texto. Assunto e corpo MUST NOT conter dado clinico nem nome de servico/procedimento (RN-31, RF-NOT-05): so "Sua consulta foi agendada", data/hora, unidade, clinico, link.
- **Eventos (RF-NOT-04, parcial):** consulta criada, remarcada, cancelada (pelo paciente ou pela clinica); lembrete 24 h e 2 h antes (mensagem com `deliver_after`; remarcar/cancelar descarta lembrete pendente pelo `dedup_key`); pagamento registrado e estorno (recibo, RF-PAG-09). E-mail vai ao e-mail do cadastro do paciente (`IPatientDirectory` ganha e-mail). Paciente sem e-mail: so in-app.
- **Historico in-app (RF-NOT-08):** `user_notifications` por conta destinataria (paciente com conta vinculada). Endpoints: `GET /api/notifications` (paginado, so as minhas), `POST /api/notifications/{id}/read`, `POST /api/notifications/read-all`, `GET /api/notifications/unread-count`. Permissao nova `notifications.read` para todos os papeis autenticados (inclusive paciente); so le as proprias.
- **SignalR (RF-NOT-12, parte app aberto):** hub `/hubs/notifications`, JWT pelo `access_token` da query (so nesse path), grupos `account:{uid}` e `unit:{tid}:{unitId}`. Backplane Redis (ja no compose) para escalar replicas no Container Apps. Mensagens: `notification` (pro paciente, so id + tipo + titulo sem dado clinico) e `agendaChanged` (pra equipe da unidade, so unitId + data; front recarrega). Equipe NAO recebe e-mail desses eventos nesta change.
- Isolamento A x B: historico, contador, marcar lido, grupo SignalR (tenant B nao entra em grupo de A). Mailpit no perfil padrao do compose (sai do `full`) para dev e E2E. Seed: algumas notificacoes para `paciente@`. OpenAPI + cliente TS regenerados.

## Fora desta change

WhatsApp, Web Push, APNs, FCM, SMS (D-95); preferencias por tipo (RF-NOT-03, sem canal opcional ainda); e-mails de conta/convite/recuperacao de senha (fluxos ainda nao existem, entram com eles); plano de tratamento para aprovar, falta registrada, conflito de agenda, consulta expirada (eventos de changes futuras); confirmar/cancelar pelo link (RF-NOT-07); template editavel (RF-NOT-10); adaptador ACS; tela (`add-notifications-ui`).

## Capabilities

### New Capabilities

- `notifications`: outbox, dispatcher, e-mail transacional, lembretes, historico in-app, tempo real.

### Modified Capabilities

- `identity-access`: catalogo ganha `notifications.read`.
- `scheduling`: criar/remarcar/cancelar enfileira notificacao na mesma transacao.

## Impact

- Requisitos: RF-NOT-01 (so e-mail), RF-NOT-02, RF-NOT-04 (parcial), RF-NOT-05, RF-NOT-08, RF-NOT-12 (parcial), RF-PAG-09, RN-31, RNF-ARQ-03/04/08.
- Decisoes: D-38, D-39, D-56, D-93, D-95, D-96.
- Pacotes novos: MailKit, Microsoft.AspNetCore.SignalR.StackExchangeRedis.
