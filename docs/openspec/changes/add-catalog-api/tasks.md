## 1. Base

- [ ] 1.1 Permissoes `catalog.*` + `RolePermissionMap` (TDD)
- [ ] 1.2 Entidades, DbContext, migration + RLS + GRANT, bundle, compose
- [ ] 1.3 Registro na API, seed dev, fixture de testes

## 2. API

- [ ] 2.1 Validador + criar/editar/listar/obter (TDD)
- [ ] 2.2 Desativar/reativar
- [ ] 2.3 Clinicos habilitados por unidade
- [ ] 2.4 `ICatalogDirectory` + implementacao

## 3. Evidencia

- [ ] 3.1 Testes de isolamento A x B por endpoint e RLS em SQL cru; `PolicyCoverageTests`
- [ ] 3.2 format, build (OpenAPI), `api:generate`, `dotnet test`, `openspec validate --all --strict`
