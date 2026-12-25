# Tarefas

- [x] Migration: tabela `patient_account_links` (tenant_id, patient_id, account_id, token_hash, status, expires_at) com RLS ENABLE + FORCE
- [x] POST account-link cria pendente + notificação com token; reenvio troca token
- [x] POST /api/me/account-link/confirm
- [x] DELETE /api/patients/{id}/account-link e DELETE /api/me/account-link com auditoria
- [x] PUT da ficha: 409 ao trocar e-mail com vínculo
- [x] Testes: cenário de ataque, token expirado/outra conta, isolamento A x B em todos os endpoints novos
- [x] Atualizar OpenAPI/contrato

## Contrato da API (para o front)

- `GET /api/patients/{id}/account-link` (privacy-requests.manage) -> `{ patientId, status: none|pending|active, expiresAt }`
- `POST /api/patients/{id}/account-link { email }` -> 200 `{ patientId, status: pending, expiresAt }`; 409 e-mail diferente ou ja vinculado; 404 sem conta verificada; reenvio troca token
- `POST /api/me/account-link/confirm { token }` (qualquer conta logada, sem org) -> 200 `{ patientId, organizationId }`; 404 token errado, expirado, usado ou de outra conta. Depois: refresh/login para ganhar a org
- `DELETE /api/patients/{id}/account-link` (privacy-requests.manage) -> 204; 404 sem vinculo
- `DELETE /api/me/account-link` (privacy.self) -> 204
- `PUT /api/patients/{id}` trocando e-mail com vinculo pendente/ativo -> 409
- Link do e-mail: `{AppBaseUrl}/confirm-account-link?token=...`
