## Why

Sem back-end nao ha onde implementar RF. Etapa 3 pede esqueleto cru do monolito modular. Decisoes D-51, D-52, D-53, D-54 fechadas.

## What Changes

- Cria `back-end/` com solution `.slnx`, `global.json` (SDK 10.0.115, rollForward latestFeature), `Directory.Build.props`, `Directory.Packages.props` (CPM), `packages.lock.json` por projeto.
- Projeto host `Clinical.Api` (ASP.NET Core). Rota versionada `/api/v1`. OpenAPI gerado. Health checks `/health/live` e `/health/ready`.
- Projeto `Clinical.SharedKernel`.
- 12 modulos esqueleto (IAM, ORG, PAC, CAT, AGE, PAG, NOT, PRO, ODO, IND, AUD, BUS). Cada um: projeto do modulo + projeto `.Contracts` publico. Modulo so expoe registro de DI.
- Testes: xUnit v3. Projeto de arquitetura (NetArchTest) valida nucleo nao depende de ODO e modulo so referencia `.Contracts` de outro modulo. Projeto de integracao com Testcontainers (PostgreSQL 18) prova health ready.
- `dotnet format` como lint.
- CI GitHub Actions: job back-end (restore locked, format verify, build, test) + job `openspec validate --all --strict`.
- AGENTS.md ganha comandos de back-end (precisa ok do Igor; arquivo protegido).

## Capabilities

### New Capabilities

- `backend-platform`: estrutura do monolito, fronteiras de modulo, health, versao de API, regras de build e teste.

### Modified Capabilities

Nenhuma.

## Impact

- Requisitos: RNF-ARQ-01, RNF-ARQ-02, RNF-ARQ-06 (parcial: versao e OpenAPI; cliente TS na change do front), RNF-OBS-02 (parcial: app e banco), RNF-DEV-02 (lado NuGet), RNF-DEV-05 (infra de teste), RNF-DEV-07 (parcial).
- Dependencias novas: xunit.v3, Testcontainers.PostgreSql, NetArchTest.Rules, Npgsql, AspNetCore.HealthChecks.NpgSql.

## Fora de escopo

- EF Core, migrations, RLS, Identity, JWT, Redis, AutoMapper, OpenTelemetry: etapa 5.
- Front-end e compose: changes seguintes.
- Qualquer RF.
