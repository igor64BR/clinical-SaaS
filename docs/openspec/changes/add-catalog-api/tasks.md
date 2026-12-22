## 1. Base

- [x] 1.1 Permissoes `catalog.*` + `RolePermissionMap` (TDD)
- [x] 1.2 Entidades, DbContext, migration + RLS + GRANT, bundle, compose
- [x] 1.3 Registro na API, seed dev, fixture de testes

## 2. API

- [x] 2.1 Validador + criar/editar/listar/obter (TDD)
- [x] 2.2 Desativar/reativar
- [x] 2.3 Clinicos habilitados por unidade
- [x] 2.4 `ICatalogDirectory` + implementacao

## 3. Evidencia

- [x] 3.1 Testes de isolamento A x B por endpoint e RLS em SQL cru; `PolicyCoverageTests`
- [x] 3.2 format, build (OpenAPI), `api:generate`, `dotnet test`, `openspec validate --all --strict`
