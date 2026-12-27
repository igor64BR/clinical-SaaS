# public-business-page Specification

## Purpose

Pagina publica da organizacao (RF-BUS-01): leitura anonima por slug, so campos publicos, com rate limit e cache.

## Requirements

### Requirement: Pagina publica por slug

API SHALL expor `GET /api/public/organizations/{slug}` anonimo com nome, unidades ativas (endereco e contato) e servicos ativos (nome e duracao) da organizacao ativa.

#### Scenario: Slug de organizacao ativa

- **WHEN** visitante anonimo pede slug de organizacao ativa
- **THEN** resposta 200 traz so unidades e servicos ativos daquela organizacao

#### Scenario: Slug desconhecido ou organizacao suspensa

- **WHEN** slug nao existe ou organizacao esta suspensa
- **THEN** resposta 404

### Requirement: So campos publicos

Resposta publica SHALL NOT conter `tenant_id`, razao social, CNPJ, preco, clinico ou dado de paciente.

#### Scenario: Campos internos ausentes

- **WHEN** visitante le pagina publica
- **THEN** corpo nao tem id do tenant, CNPJ, razao social nem preco

### Requirement: Isolamento na pagina publica

Leitura publica SHALL respeitar RLS: unidades e servicos lidos em escopo preso ao tenant do slug.

#### Scenario: Tenant A x B

- **WHEN** visitante le slug de A
- **THEN** nenhuma unidade ou servico de B aparece

### Requirement: Rate limit e cache

Endpoint publico SHALL limitar requisicoes por IP (padrao 60/min, 429) e SHALL responder com cache publico de 60 s.

#### Scenario: Excesso de requisicoes

- **WHEN** mesmo IP passa do limite no minuto
- **THEN** resposta 429 com ProblemDetails
