## 1. Contratos e persistencia

- [ ] 1.1 Teste RED: RLS do schema `scheduling` como `clinical_app` + exclusao de sobreposicao
- [ ] 1.2 `SchedulingDbContext`, migration (tabelas, `btree_gist`, exclusao, RLS, GRANTs), bundle no `migrate`
- [ ] 1.3 `IMembershipDirectory` (Identity.Contracts) e `IPatientDirectory` (Patients.Contracts) + impl
- [ ] 1.4 Permissoes `scheduling.*` + `RolePermissionMap`

## 2. Calculo de agenda

- [ ] 2.1 Teste RED (unidade): faixas, excecoes, passo = duracao, fuso, passado
- [ ] 2.2 `ScheduleCalculator` e maquina de estado RN-01

## 3. Endpoints

- [ ] 3.1 Expediente e excecoes (leitura, PUT, POST, DELETE)
- [ ] 3.2 `GET /api/scheduling/availability`
- [ ] 3.3 Consultas: criar, obter, listar, remarcar, confirmar, cancelar, realizada, falta

## 4. Fechamento

- [ ] 4.1 Isolamento A x B em todos os endpoints; `PolicyCoverageTests`; corrida de sobreposicao
- [ ] 4.2 Seed de dev; OpenAPI + cliente TS; `openspec validate --all --strict`
