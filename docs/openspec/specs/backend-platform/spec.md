# backend-platform Specification

## Purpose

Base do back-end. Monolito modular .NET 10. Fronteira entre modulos, nucleo livre de especialidade, health checks, API versionada e build reproduzivel.

## Requirements

### Requirement: Modulos com fronteira explicita

O back-end SHALL ter um projeto por modulo da secao 4 e um projeto `.Contracts` publico por modulo. Modulo MUST referenciar outro modulo so via `.Contracts`.

#### Scenario: Referencia direta entre modulos

- **WHEN** projeto de modulo referencia projeto de implementacao de outro modulo
- **THEN** teste de arquitetura falha

#### Scenario: Todos os modulos registrados

- **WHEN** host sobe
- **THEN** os 12 modulos estao registrados no DI

### Requirement: Nucleo nao depende de especialidade

Modulo de nucleo MUST NOT depender de ODO nem de `ODO.Contracts` (RNF-ARQ-02).

#### Scenario: Nucleo referencia ODO

- **WHEN** qualquer modulo de nucleo referencia tipo de ODO
- **THEN** teste de arquitetura falha

#### Scenario: ODO referencia nucleo

- **WHEN** ODO referencia `.Contracts` de modulo de nucleo
- **THEN** teste de arquitetura passa

### Requirement: Health checks

A API SHALL expor `GET /health/live` e `GET /health/ready`. Ready MUST checar PostgreSQL.

#### Scenario: Banco disponivel

- **WHEN** PostgreSQL responde
- **THEN** `/health/ready` retorna 200

#### Scenario: Banco fora

- **WHEN** PostgreSQL nao responde
- **THEN** `/health/ready` retorna 503
- **AND** `/health/live` retorna 200

### Requirement: API versionada com contrato OpenAPI

Rotas de negocio SHALL viver sob `/api/v1`. Contrato OpenAPI SHALL ser gerado em dev.

#### Scenario: Documento OpenAPI

- **WHEN** ambiente Development
- **THEN** `GET /openapi/v1.json` retorna documento valido

### Requirement: Build reproduzivel

Restore MUST usar lockfile. Versao de SDK MUST vir de `global.json`. Versao de pacote MUST vir de `Directory.Packages.props`.

#### Scenario: Lockfile desatualizado

- **WHEN** CI roda restore em modo travado e lockfile nao bate
- **THEN** CI falha

#### Scenario: Formatacao fora do padrao

- **WHEN** `dotnet format --verify-no-changes` acha diferenca
- **THEN** CI falha
