# api-contract Specification

## Purpose

OpenAPI gerado pelo ASP.NET Core como fonte do contrato e cliente TS gerado e commitado.

## Requirements

### Requirement: OpenAPI como fonte do contrato

Documento OpenAPI SHALL ser gerado pelo ASP.NET Core no build e salvo em `back-end/openapi/clinical.json` (D-85). Cada endpoint SHALL declarar respostas (incluindo 401, 403, 400 ProblemDetails) e esquema de seguranca bearer.

#### Scenario: Documento atualizado

- **WHEN** `dotnet build` roda
- **THEN** `back-end/openapi/clinical.json` reflete os endpoints mapeados

### Requirement: Cliente TS gerado e commitado

Cliente TS e tipos SHALL ser gerados de `back-end/openapi/clinical.json` para `front-end/src/app/api/generated` por script npm e commitados. MSW SHALL usar esses tipos (D-85, D-94). Codigo gerado MUST NOT ser editado a mao.

#### Scenario: Contrato divergente na CI

- **GIVEN** endpoint mudou e cliente nao foi regenerado
- **WHEN** CI exporta OpenAPI e roda o gerador
- **THEN** `git diff --exit-code` falha e a CI quebra
