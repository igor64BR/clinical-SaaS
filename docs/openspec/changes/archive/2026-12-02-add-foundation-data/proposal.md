## Why

Etapa 5 comeca por fatia vertical por modulo (D-81). Nenhum modulo grava dado sem base de persistencia, isolamento de tenant e seed. Fundacao primeiro, sem feature de negocio (D-82).

## What Changes

- EF Core + Npgsql no back-end. Um `DbContext` por modulo, cada um no proprio schema Postgres (D-84).
- `SharedKernel` ganha base de persistencia: `ITenantContext`, entidade com `TenantId`, global query filter por tenant, interceptor que seta `app.tenant_id` na conexao (D-83).
- Primeiro dado real: schema `organizations` com `tenants` (registro global, sem RLS) e `units` (com `tenant_id` e RLS). Campos minimos para seed e teste; CRUD e telas ficam na E5.2.
- RLS: policy por `tenant_id = current_setting('app.tenant_id')`, `ENABLE` + `FORCE`, GRANTs. Tudo via `migrationBuilder.Sql` em migration EF (D-87).
- Roles Postgres: `clinical_migrator` (owner), `clinical_app` (sem BYPASSRLS), `clinical_platform` (super admin, bypass so leitura, auditado depois em E5.8) (D-86). CREATE ROLE no init do container dev (`compose` monta script) e documentado para Azure. Unico SQL fora do EF.
- Migrations aplicadas por bundle EF (`dotnet ef migrations bundle`) em servico `migrate` do compose, executado antes do `back`. App nao migra ao subir (D-87).
- Seed de dev deterministico por comando (`Clinical.DevSeed`, Bogus, seed fixo), so Development/Test (D-88). Nesta change: 2 tenants, 2 unidades cada. Cada modulo seguinte estende o seed (usuarios por papel em E5.2, pacientes em E5.3, servicos em E5.4...).
- Teste de isolamento: helper reutilizavel de Testcontainers que cria dados em tenant A e B e prova que app nao le nem escreve dado do outro; aplicado na tabela `units` no nivel de banco (RLS direto) e de EF (filtro). Endpoint ainda nao existe; helper fica pronto para todo endpoint (D-89).
- OpenTelemetry: traces, metricas e logs com correlation id; instrumentacao ASP.NET Core, HttpClient, Npgsql/EF; exportador OTLP configuravel, console em dev (D-90).

## Capabilities

### New Capabilities

- `data-foundation`: persistencia por modulo, isolamento de tenant (RLS + filtro), roles de banco, migrations por bundle, seed de dev, observabilidade.

### Modified Capabilities

- `dev-environment`: servico `migrate` e init de roles no compose; comando de seed.

## Impact

- Requisitos: RNF-TEN-01, RNF-TEN-03 (base), RNF-TEN-06 (role, parcial), RNF-DAD-01, RNF-DAD-02, RNF-DEV-04 (parcial: organizacao e unidades), RNF-OBS-01.
- Decisoes: D-81..D-90.
- Dependencias novas: Microsoft.EntityFrameworkCore, Npgsql.EntityFrameworkCore.PostgreSQL, Microsoft.EntityFrameworkCore.Design, dotnet-ef (tool local), Bogus, OpenTelemetry.\*.

## Fora de escopo

- Identity, JWT, refresh, `/me/context`, shell, Playwright: E5.2.
- Endpoints de negocio e telas.
- Redis e outbox (D-90).
- Auditoria do bypass do super admin: E5.8.
- Provisionamento real no Azure (so documentado).
