## 1. Dados

- [ ] 1.1 DbContext + schema `medical_records`, entidades MedicalRecord, AnamnesisVersion, Evolution, Addendum; RLS ENABLE+FORCE; GRANT SELECT/INSERT
- [ ] 1.2 `audit.clinical_access_events` append-only
- [ ] 1.3 Migration + bundle + passo `migrate`

## 2. Contratos

- [ ] 2.1 `IAnamnesisTemplate`, `IEvolutionExtension` (MedicalRecords.Contracts); template odonto em Dentistry
- [ ] 2.2 `IAppointmentDirectory.HasAppointmentInUnits` (Scheduling.Contracts)
- [ ] 2.3 Permissoes `medical-records.read/write` no RolePermissionMap

## 3. API (TDD)

- [ ] 3.1 Politica de escopo RN-23 + 403 auditado
- [ ] 3.2 Rotas prontuario, anamnese, evolucao, adendo, template
- [ ] 3.3 Auditoria de acesso em toda rota

## 4. Testes

- [ ] 4.1 Isolamento A x B em todo endpoint
- [ ] 4.2 Matriz de papeis e clinico fora de escopo
- [ ] 4.3 Append-only: UPDATE/DELETE negado no banco

## 5. Fechamento

- [ ] 5.1 Seed, OpenAPI, cliente TS, CI verde

## 6. Follow-ups (fora desta change)

- [ ] 6.1 RN-22: validar CRO ativo do clinico (hoje so papel clinico)
- [ ] 6.2 P-05: substituir anamnese odonto provisoria apos decisao
