## 1. Contratos e persistencia

- [x] 1.1 Teste RED: RLS do schema `scheduling` como `clinical_app` + exclusao de sobreposicao
- [x] 1.2 `SchedulingDbContext`, migration (tabelas, `btree_gist`, exclusao, RLS, GRANTs), bundle no `migrate`
- [x] 1.3 `IMembershipDirectory` (Identity.Contracts) e `IPatientDirectory` (Patients.Contracts) + impl
- [x] 1.4 Permissoes `scheduling.*` + `RolePermissionMap`

## 2. Calculo de agenda

- [x] 2.1 Teste RED (unidade): faixas, excecoes, passo = duracao, fuso, passado
- [x] 2.2 `ScheduleCalculator` e maquina de estado RN-01

## 3. Endpoints

- [x] 3.1 Expediente e excecoes (leitura, PUT, POST, DELETE)
- [x] 3.2 `GET /api/scheduling/availability`
- [x] 3.3 Consultas: criar, obter, listar, remarcar, confirmar, cancelar, realizada, falta

## 4. Fechamento

- [x] 4.1 Isolamento A x B em todos os endpoints; `PolicyCoverageTests`; corrida de sobreposicao
- [x] 4.2 Seed de dev; OpenAPI + cliente TS; `openspec validate --all --strict`
