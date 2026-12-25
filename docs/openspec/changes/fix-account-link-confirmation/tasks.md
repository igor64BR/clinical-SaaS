# Tarefas

- [ ] Migration: tabela `patient_account_links` (tenant_id, patient_id, account_id, token_hash, status, expires_at) com RLS ENABLE + FORCE
- [ ] POST account-link cria pendente + notificação com token; reenvio troca token
- [ ] POST /api/me/account-link/confirm
- [ ] DELETE /api/patients/{id}/account-link e DELETE /api/me/account-link com auditoria
- [ ] PUT da ficha: 409 ao trocar e-mail com vínculo
- [ ] Testes: cenário de ataque, token expirado/outra conta, isolamento A x B em todos os endpoints novos
- [ ] Atualizar OpenAPI/contrato
