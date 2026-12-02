## 1. Base EF

- [x] 1.1 Pacotes no CPM (EF Core, Npgsql EF, Design, Bogus, OpenTelemetry); tool local `dotnet-ef`; lockfiles
- [x] 1.2 Teste RED: filtro de tenant e interceptor (integracao, Testcontainers)
- [x] 1.3 SharedKernel: `ITenantContext`, `ITenantOwned`, `ModuleDbContext`, `TenantConnectionInterceptor`, convencoes
- [x] 1.4 `OrganizationsDbContext` com `Tenant` e `Unit`; migration inicial via `dotnet ef`

## 2. RLS e roles

- [x] 2.1 Teste RED: leitura/escrita cross-tenant via SQL como `clinical_app`, sem tenant, pool reaproveitado
- [x] 2.2 Helper `EnableTenantRls`; migration EF de RLS + GRANT
- [x] 2.3 Init de roles no container dev; doc de provisionamento Azure
- [x] 2.4 Helper reutilizavel de teste de isolamento (tenant A x B) para endpoints futuros

## 3. Migrations e compose

- [x] 3.1 Bundle EF por contexto; servico `migrate`; `back` como `clinical_app`
- [x] 3.2 Teste: app nao migra ao subir

## 4. Seed

- [x] 4.1 Teste RED: seed idempotente e bloqueado em Production
- [x] 4.2 `Clinical.DevSeed` com `IDevSeeder`; seeder de Organizations; servico compose `seed`

## 5. Observabilidade

- [x] 5.1 Teste RED: `X-Correlation-Id` = trace id
- [x] 5.2 `AddClinicalTelemetry()`; exportador OTLP/console

## 6. Entrega

- [ ] 6.1 AGENTS.md: comandos de migration, bundle e seed (ok do Igor)
- [x] 6.2 format, build, testes no host e no container; `openspec validate --all --strict`
- [ ] 6.3 Gate 2 - grill-me da entrega com o Igor; PR; CI verde; merge
