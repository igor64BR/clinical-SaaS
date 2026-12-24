## 1. Persistencia e contratos

- [x] 1.1 Teste RED: RLS do schema `notifications` como `clinical_app`; `due_tenants()` so devolve ids
- [x] 1.2 `NotificationsDbContext`, migration (outbox_messages, user_notifications, funcao, RLS, GRANTs), bundle no `migrate`
- [x] 1.3 `INotificationOutbox` (Contracts) com transacao compartilhada; `IPatientDirectory` com e-mail
- [x] 1.4 Permissao `notifications.read` + `RolePermissionMap`

## 2. Envio

- [x] 2.1 Teste RED: dispatcher entrega, retry exponencial, `dead` apos 5, `deliver_after`, descarte por `dedup_key`
- [x] 2.2 `IEmailSender` + adaptador SMTP (MailKit); templates pt-BR sem dado clinico (teste de assunto/corpo)
- [x] 2.3 Dispatcher `BackgroundService` por tenant com SKIP LOCKED
- [x] 2.4 Mailpit no perfil padrao do compose; teste de integracao contra SMTP real (Testcontainers)

## 3. Eventos

- [x] 3.1 Scheduling: criar/remarcar/cancelar enfileira e-mail + lembretes 24 h/2 h; remarcar/cancelar descarta lembretes
- [x] 3.2 Payments: pagamento e estorno enfileiram recibo

## 4. In-app e tempo real

- [x] 4.1 Endpoints `GET /api/notifications`, `unread-count`, `{id}/read`, `read-all`
- [x] 4.2 Hub `/hubs/notifications`, JWT por query, grupos conta/unidade, backplane Redis
- [x] 4.3 `agendaChanged` para a unidade e `notification` para a conta

## 5. Fechamento

- [x] 5.1 Isolamento A x B (endpoints + grupos SignalR); `PolicyCoverageTests`
- [x] 5.2 Seed de dev; OpenAPI + cliente TS; `openspec validate --all --strict`
