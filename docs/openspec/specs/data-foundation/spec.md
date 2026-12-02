# data-foundation Specification

## Purpose

Persistencia do back-end. DbContext e schema por modulo, isolamento de tenant com RLS e filtro do EF, roles do Postgres, migrations por bundle EF, seed de dev e observabilidade.

## Requirements

### Requirement: Persistencia por modulo

Cada modulo com tabela SHALL ter `DbContext` proprio e schema Postgres proprio (D-84). Migrations MUST ser EF Core.

#### Scenario: Schema do modulo

- **WHEN** migrations do modulo Organizations sao aplicadas
- **THEN** tabelas ficam no schema `organizations` com historico proprio

### Requirement: Isolamento de tenant no banco

Toda tabela com dado de tenant SHALL ter `tenant_id` e RLS com `ENABLE` e `FORCE`. Role `clinical_app` MUST NOT ter BYPASSRLS (RNF-TEN-01, D-83, D-86).

#### Scenario: Leitura de outro tenant via SQL

- **GIVEN** unidades do tenant A e do tenant B
- **WHEN** conexao `clinical_app` com `app.tenant_id` = A faz `SELECT` em `organizations.units` sem filtro
- **THEN** so unidades de A voltam

#### Scenario: Escrita em outro tenant via SQL

- **GIVEN** conexao `clinical_app` com `app.tenant_id` = A
- **WHEN** faz `INSERT` de unidade com `tenant_id` = B
- **THEN** banco rejeita por policy

#### Scenario: Sem tenant definido

- **WHEN** conexao `clinical_app` sem `app.tenant_id` le `organizations.units`
- **THEN** nenhuma linha volta

### Requirement: Isolamento de tenant no EF

`DbContext` de modulo SHALL aplicar filtro global por tenant e setar `app.tenant_id` em toda conexao aberta (D-83).

#### Scenario: Consulta EF

- **GIVEN** tenant context = A
- **WHEN** consulta EF lista unidades
- **THEN** so unidades de A voltam

#### Scenario: Conexao reaproveitada do pool

- **GIVEN** requisicao do tenant A e depois do tenant B na mesma conexao fisica
- **WHEN** B consulta unidades
- **THEN** nenhuma unidade de A volta

### Requirement: Migrations fora do app

App MUST NOT aplicar migration ao subir. Migrations SHALL rodar por bundle EF em processo separado com role `clinical_migrator` (D-87).

#### Scenario: Ambiente dev

- **WHEN** `docker compose up`
- **THEN** servico `migrate` aplica bundles e termina antes do `back` subir

### Requirement: Seed de desenvolvimento

Seed SHALL ser deterministico, idempotente e restrito a Development/Test. Nunca dado real (RNF-DEV-04, D-88).

#### Scenario: Seed repetido

- **WHEN** seed roda duas vezes
- **THEN** banco tem os mesmos 2 tenants e 4 unidades, mesmos IDs

#### Scenario: Ambiente de producao

- **WHEN** seed roda com ambiente Production
- **THEN** processo sai com erro sem gravar nada

### Requirement: Observabilidade

Host SHALL emitir traces, metricas e logs via OpenTelemetry com correlation id por requisicao (RNF-OBS-01). Trace MUST NOT conter parametro de SQL.

#### Scenario: Correlation id

- **WHEN** cliente chama `/health/ready`
- **THEN** resposta traz `X-Correlation-Id` igual ao trace id
