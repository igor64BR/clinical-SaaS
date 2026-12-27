# Design

## Recuperação de senha

- `password_reset_tokens`: `id`, `user_id` (FK users), `token_hash` (SHA-256 hex, único), `expires_at`, `used_at`, `created_at`. Sem `tenant_id` e sem RLS: dado global do usuário, igual `users` e `refresh_tokens`. `clinical_app` tem SELECT/INSERT/UPDATE.
- `forgot`: valida formato, enfileira o e-mail em canal em memória e devolve 202 com o mesmo corpo. Todo o trabalho (buscar conta, gerar token, gravar hash, enviar) roda no worker: tempo da resposta não depende de a conta existir.
- Worker: pedido novo marca tokens abertos do usuário como gastos (só o último vale). Envia `{AppBaseUrl}/redefinir-senha?token=...`.
- Rate limit: política por IP no rate limiter do ASP.NET (5 / 15 min). Limite por e-mail (hash do e-mail normalizado, 5 / 15 min) via `PartitionedRateLimiter`; estourou, descarta em silêncio e ainda 202.
- `reset`: token inválido, expirado ou usado dá 400 genérico. Valida a senha (regras do Identity) só depois do token. Transação: claim atômico `UPDATE ... WHERE used_at IS NULL AND expires_at > now`, grava hash novo, novo security stamp, zera falhas e bloqueio, revoga todos os refresh tokens (`RefreshTokenStore.RevokeAllOfUserAsync`).
- Nunca logar e-mail nem token.

## Convites

- `invitations`: `id`, `tenant_id`, `unit_id`, `email` (minúsculo), `role` (`secretary|clinician|admin`), `token_hash`, `status` (`pending|accepted|revoked`), `expires_at`, `invited_by`, `created_at`, `updated_at`, `accepted_at`, `accepted_by`. RLS ENABLE + FORCE (`tenant_isolation`). Índice único parcial em (`unit_id`, `email`, `role`) onde `status = 'pending'`. `expired` é calculado: pendente com `expires_at <= agora`.
- Token: `base64url(tenantId 16 bytes) + "." + base64url(32 bytes)`. Só o hash do token inteiro é gravado. O prefixo só diz em qual tenant procurar; sem o resto o hash não bate.
- Admin (`invitations.manage`): cria (valida unidade ativa do tenant, papel, e-mail, duplicidade com convite pendente ou vínculo existente: 409), lista, reenvia (token novo, +7 dias, token velho morre), revoga. Aceito não reenvia nem revoga (409). Outro tenant: 404.
- E-mail pela outbox (`team.invitation`), link `{AppBaseUrl}/aceitar-convite?token=...`. Reenvio troca o `dedup_key`.
- Aceite anônimo: liga `TenantContext.TenantId` ao prefixo, busca por hash sob RLS. Inválido, expirado, revogado ou aceito: 404 genérico. Conta nova exige `name` e `password` (regras do Identity). Conta existente só ganha o vínculo; senha e nome não mudam. Cria `UnitMembership`, marca `accepted`. Transação única; vínculo repetido vira sucesso idempotente só se o convite ainda estava pendente.
- Conta de super admin nunca entra em equipe (criar dá 409, aceite dá 404). Conta ligada a ficha de paciente não aceita papel de equipe (409, regra do spec: paciente sem vínculo de equipe).
- Rate limit por IP nos dois endpoints de aceite (20 / 15 min) e no `reset` (10 / 15 min).
- Todo 403 já cai em `audit.access_denied_events`.

## Banco

- Migration única do módulo Identity pela CLI do EF: tabelas, RLS, GRANTs; `INSERT` em `identity.users` para `clinical_app`.
