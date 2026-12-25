## 1. Permissoes e persistencia

- [x] 1.1 Teste RED: `platform.*` so para flag super admin; nunca dado clinico (`PolicyCoverageTests`)
- [x] 1.2 Migration Organizations: legal_name, cnpj, slug, status, suspended_at; migration Audit: platform_access_events; visoes `platform.*_v` + GRANT SELECT a `clinical_platform`
- [x] 1.3 Conexao `clinical_platform` (DbContext de leitura) + teste que nao le schemas clinicos

## 2. Organizacoes

- [x] 2.1 Teste RED: criar org (CNPJ/slug unicos), convite via outbox, listar/detalhar
- [x] 2.2 Suspender/reativar com motivo; login/refresh/policy negam org suspensa

## 3. Auditoria e visao geral

- [x] 3.1 Middleware/filtro grava `platform_access_events` em todo `/api/platform/*`
- [x] 3.2 Suporte com `reason` obrigatorio; `GET /api/platform/audit`; `GET /api/platform/overview`

## 4. Fechamento

- [x] 4.1 403 auditado para equipe/paciente em todo `/api/platform/*`; isolamento
- [x] 4.2 Seed; OpenAPI + cliente TS; `openspec validate --all --strict`
