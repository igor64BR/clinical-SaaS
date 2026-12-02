## Context

Back-end tem host + 12 modulos esqueleto, health e Testcontainers. Sem EF. Decisoes D-81..D-90.

## Decisoes de design

### Tenant context

- `ITenantContext` (SharedKernel) com `TenantId?` e `IsPlatform`. Nesta change preenchido por middleware de dev/teste; E5.2 troca por claim do JWT (RNF-TEN-02). Nunca de parametro livre do cliente.
- `TenantConnectionInterceptor` (`DbConnectionInterceptor`): ao abrir conexao executa `SELECT set_config('app.tenant_id', @id, false)`; ao devolver ao pool, reset (`DISCARD ALL` ja e padrao do Npgsql no reset). Sem tenant: valor vazio -> policy nega tudo.
- Global query filter em toda entidade `ITenantOwned`: `e.TenantId == tenantContext.TenantId`. Defesa dupla (D-83).

### DbContext por modulo

- `ModuleDbContext` base no SharedKernel: aplica schema padrao, filtro de tenant, convencoes (snake_case, `timestamptz`, `numeric(12,2)`).
- Migrations por contexto, historico em `<schema>.__ef_migrations_history`.
- Nesta change so `OrganizationsDbContext`. Outros modulos ganham contexto quando tiverem tabela.

### RLS e roles

- Migration EF `AddRls` em cada tabela com tenant: `ALTER TABLE ... ENABLE/FORCE ROW LEVEL SECURITY`; `CREATE POLICY tenant_isolation ... USING (tenant_id = nullif(current_setting('app.tenant_id', true),'')::uuid) WITH CHECK (mesma)`; `GRANT` para `clinical_app`.
- Helper `MigrationBuilder.EnableTenantRls(schema, table)` evita SQL repetido.
- Roles criadas fora do EF (unica excecao de D-87): `docker/postgres/init/01-roles.sql` no compose; doc em `docs/` para Azure. Senhas so por variavel de ambiente.
- `clinical_platform`: BYPASSRLS, so SELECT. Usado so em caminho de plataforma (E5.8).

### Migrations e bundle

- Tool local `dotnet-ef` em `.config/dotnet-tools.json` (versao travada).
- Bundle gerado por contexto; servico compose `migrate` (perfil padrao) roda bundles com conexao de `clinical_migrator` e termina; `back` depende de `service_completed_successfully`.
- Testes de integracao aplicam migrations via `Database.MigrateAsync()` do proprio EF no container de teste (ainda EF).

### Seed

- Projeto `Clinical.DevSeed` (console). Bogus com `Randomizer.Seed` fixo. Idempotente: IDs deterministicos (UUID v5 por nome), upsert.
- Recusa rodar fora de Development/Test.
- Interface `IDevSeeder` por modulo com ordem; modulos futuros registram o seu.
- Comando: `dotnet run --project src/Clinical.DevSeed`; compose ganha servico `seed` no perfil `seed`.

### Observabilidade

- `AddClinicalTelemetry()` no host: resource `clinical-api`, tracing (AspNetCore, HttpClient, Npgsql), metrics (AspNetCore, runtime), logging OTel. Correlation id = trace id, devolvido no header `traceparent`/`X-Correlation-Id`.
- Exportador OTLP se `OTEL_EXPORTER_OTLP_ENDPOINT` definido; senao console em Development.
- Log nunca com dado pessoal (RNF-SEG-08): sem parametros de SQL nos traces.

## Riscos

- Pool de conexao reaproveitando `app.tenant_id`: mitigado por set em toda abertura + teste que alterna tenants na mesma conexao do pool.
- Migration rodando como owner com FORCE RLS: owner tambem cai na policy; migrations de dado usam `SET app.tenant_id` ou role sem FORCE. Validar no teste.
