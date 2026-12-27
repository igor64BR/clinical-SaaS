## 1. Dados

- [x] 1.1 DbContext + schema `medical_records`, entidades MedicalRecord, AnamnesisVersion, Evolution, Addendum; RLS ENABLE+FORCE; GRANT SELECT/INSERT
- [x] 1.2 `audit.clinical_access_events` append-only
- [x] 1.3 Migration + bundle + passo `migrate`

## 2. Contratos

- [x] 2.1 `IAnamnesisTemplate`, `IEvolutionExtension` (MedicalRecords.Contracts); template odonto em Dentistry
- [x] 2.2 `IAppointmentDirectory.HasAppointmentInUnits` (Scheduling.Contracts)
- [x] 2.3 Permissoes `medical-records.read/write` no RolePermissionMap

## 3. API (TDD)

- [x] 3.1 Politica de escopo RN-23 + 403 auditado
- [x] 3.2 Rotas prontuario, anamnese, evolucao, adendo, template
- [x] 3.3 Auditoria de acesso em toda rota

## 4. Testes

- [x] 4.1 Isolamento A x B em todo endpoint
- [x] 4.2 Matriz de papeis e clinico fora de escopo
- [x] 4.3 Append-only: UPDATE/DELETE negado no banco

## 5. Fechamento

- [x] 5.1 Seed, OpenAPI, cliente TS, CI verde

## 6. Follow-ups (fora desta change)

- [x] 6.1 RN-22: validar CRO ativo do clinico -> movido p/ E6 (IAM-14)
- [x] 6.2 P-05: anamnese odonto provisoria -> pendente decisao P-05, fora desta change
