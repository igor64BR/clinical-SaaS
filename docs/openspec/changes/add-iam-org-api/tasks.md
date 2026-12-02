## 1. Persistencia do Identity

- [ ] 1.1 Teste RED (SQL como `clinical_app`): vinculo proprio entre tenants, vinculo alheio oculto, escrita cross-tenant rejeitada
- [ ] 1.2 Interceptor seta `app.user_id`; helper `EnableSelfReadPolicy`
- [ ] 1.3 `IdentityDbContext` (schema `identity`), `users` com `is_platform_admin`, `unit_memberships`, `refresh_tokens`; migration via `dotnet ef`; bundle no `migrate`

## 2. Login e tokens

- [ ] 2.1 Teste RED: login 1 org, varias orgs, e-mail inexistente, bloqueio apos 5 falhas, senha < 10
- [ ] 2.2 Emissao de JWT (`sub`, `tid`, `uid`, `sid`), endpoint `login`, rate limit
- [ ] 2.3 Teste RED: rotacao, reuso revoga familia, corrida, cookie web x corpo nativo
- [ ] 2.4 Servico de refresh e endpoint `refresh`
- [ ] 2.5 Teste RED + implementacao: `logout`, `logout-all`

## 3. Contexto e troca

- [ ] 3.1 Teste RED: `select-organization` com e sem vinculo, `switch-unit` mesma org, outro tenant, unidade inativa
- [ ] 3.2 Middleware de contexto, rotas `AllowWithoutTenant`, endpoints de troca
- [ ] 3.3 Teste RED + implementacao: `GET /me/organizations` e `GET /me/context` por papel (paciente, super admin, uniao de papeis)

## 4. Autorizacao e auditoria

- [ ] 4.1 Teste RED: vinculo removido com token valido -> 403; teste de arquitetura de policy obrigatoria
- [ ] 4.2 `Permissions`, `RolePermissionMap`, policy provider e handler, `.RequirePermission()`
- [ ] 4.3 Teste RED: 403 grava evento sem dado pessoal; isolamento A x B dos eventos
- [ ] 4.4 Tabela `audit.access_denied_events` (migration + RLS), recorder e result handler

## 5. Unidades

- [ ] 5.1 Teste RED: CRUD do admin, validacao, leitura de secretario/clinico, 403 de escrita, isolamento A x B (`TenantIsolationAssertions`)
- [ ] 5.2 Colunas novas em `units` (migration), `IUnitDirectory` no contrato, endpoints

## 6. Contrato e seed

- [ ] 6.1 Export OpenAPI no build para `back-end/openapi/clinical.json`
- [ ] 6.2 `npm run api:generate` no front; cliente commitado; passo de diff na CI
- [ ] 6.3 Teste RED + seeder de Identity: 1 usuario por papel, multi-papel, multi-org; idempotente

## 7. Entrega

- [ ] 7.1 AGENTS.md: comandos de geracao do cliente e usuarios do seed
- [ ] 7.2 format, build, testes no host e no container; compose `migrate` + `seed`; `openspec validate --all --strict`
- [ ] 7.3 Gate 2 - grill-me da entrega com o Igor; PR; CI verde; merge
