## 1. Modulo e persistencia

- [x] 1.1 Esqueleto `Clinical.Patients` + `.Contracts`; teste de arquitetura
- [x] 1.2 Teste RED (SQL como `clinical_app`): isolamento A x B em `patients` e `guardianships`
- [x] 1.3 `PatientsDbContext` (schema `patients`), migration com RLS, `pg_trgm`, `unaccent`, GRANTs; bundle no `migrate`

## 2. Cifra e blind index

- [x] 2.1 Teste RED: normalizacao, determinismo por tenant, tenants diferentes geram indices diferentes
- [x] 2.2 Servico de cifra (AES-GCM) e blind index (HMAC); chaves por configuracao

## 3. Cadastro

- [x] 3.1 Teste RED: criar, CPF duplicado 409, menor sem responsavel 400, editar, troca de CPF auditada
- [x] 3.2 Permissoes `patients.*`, endpoints `POST/PUT/GET {id}`, `PUT {id}/document`

## 4. Busca

- [x] 4.1 Teste RED: por CPF, por celular, por nome sem acento, paginacao
- [x] 4.2 `GET /patients?q=`

## 5. Responsavel legal

- [x] 5.1 Teste RED: vincular, conferir documento, remover, responsavel de outra org rejeitado
- [x] 5.2 Endpoints de guardians

## 6. Fechamento

- [x] 6.1 Isolamento A x B em todos os endpoints (`TenantIsolationAssertions`); `PolicyCoverageTests`
- [x] 6.2 Seed de dev (2 orgs, menor com responsavel)
- [x] 6.3 OpenAPI + `npm run api:generate`; CI verde
