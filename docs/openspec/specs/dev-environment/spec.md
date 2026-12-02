# dev-environment Specification

## Purpose

Ambiente local em containers. Sobe com um comando, recompila ao salvar e mantem dependencias no host e no container.

## Requirements

### Requirement: Ambiente sobe com um comando

`docker compose up` SHALL subir front, back, PostgreSQL e Redis. Perfil `full` SHALL adicionar Mailpit e Azurite.

#### Scenario: Perfil padrao

- **WHEN** `docker compose up --wait` roda num clone limpo apos `npm ci` e `dotnet restore` no host
- **THEN** `GET http://localhost:5080/health/ready` retorna 200
- **AND** `GET http://localhost:4200/` retorna o app

#### Scenario: Perfil full

- **WHEN** `docker compose --profile full up --wait` roda
- **THEN** Mailpit responde em 8025 e Azurite em 10000

### Requirement: Hot-reload

Mudanca de codigo no host SHALL refletir no container sem rebuild de imagem.

#### Scenario: Back-end

- **WHEN** arquivo `.cs` da API muda no host
- **THEN** `dotnet watch` recompila e API volta a responder

#### Scenario: Front-end

- **WHEN** arquivo do front muda no host
- **THEN** `ng serve` recompila

### Requirement: Dependencias no host e no container

Dependencias MUST existir no host e no container. Compose MUST NOT montar volume anonimo ou nomeado sobre `node_modules`. Arquivo criado pelo container MUST NOT ficar com dono root.

#### Scenario: IDE no host

- **WHEN** compose esta rodando
- **THEN** `front-end/node_modules` no host continua completo e legivel pela IDE

#### Scenario: Build do host apos container

- **WHEN** container compilou o back-end
- **THEN** `dotnet build` no host segue sem erro de assets
