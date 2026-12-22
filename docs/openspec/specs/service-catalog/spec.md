# service-catalog Specification

## Purpose

Catalogo minimo de servicos por organizacao: nome, duracao, preco, ativar e desativar, clinicos habilitados por unidade e consulta entre modulos, com isolamento por tenant.

## Requirements

### Requirement: Servico do catalogo

Equipe com `catalog.manage` SHALL criar e editar servico com nome (1 a 120 caracteres), duracao em minutos (inteiro de 5 a 480) e preco (>= 0, 2 casas). Servico MUST pertencer a uma org (`tenant_id`) e nascer ativo. Nome MUST ser unico por org entre servicos, sem diferenciar maiusculas.

#### Scenario: Admin cria servico

- **GIVEN** admin com `catalog.manage`
- **WHEN** `POST /api/catalog/services` com nome, duracao 30, preco 150
- **THEN** 201 com servico ativo e lista de clinicos vazia

#### Scenario: Dados invalidos

- **GIVEN** admin
- **WHEN** envia duracao 0 ou preco negativo ou nome vazio
- **THEN** 400 com erro por campo

#### Scenario: Nome repetido

- **GIVEN** servico "Limpeza" na org
- **WHEN** admin cria "limpeza"
- **THEN** 409

### Requirement: Listar e obter

Equipe com `catalog.read` SHALL listar e obter servicos da propria org. Lista MUST trazer so ativos por padrao; `includeInactive=true` traz todos. Lista aceita `unitId` e entao mostra so servicos com ao menos um clinico habilitado na unidade.

#### Scenario: Secretario le

- **GIVEN** secretario com `catalog.read`
- **WHEN** `GET /api/catalog/services`
- **THEN** 200 com servicos ativos da org e clinicos habilitados por unidade

#### Scenario: Secretario nao escreve

- **GIVEN** secretario ou clinico
- **WHEN** `POST /api/catalog/services`
- **THEN** 403 auditado

### Requirement: Desativar e reativar

Admin SHALL desativar servico (`POST .../{id}/deactivate`) e reativar (`POST .../{id}/activate`). Desativar MUST NOT apagar dado. Servico inativo MUST NOT ser agendavel.

#### Scenario: Desativar

- **GIVEN** servico ativo
- **WHEN** admin desativa
- **THEN** 204; lista padrao nao mostra; `includeInactive=true` mostra com `isActive=false`

### Requirement: Clinicos habilitados por unidade

Admin SHALL definir clinicos habilitados de um servico em uma unidade (`PUT /api/catalog/services/{id}/clinicians` com `unitId` e `clinicianIds`). Operacao MUST substituir a lista da unidade e ignorar repetidos. Unidade MUST existir na org e estar ativa; senao 404. Maximo 100 clinicos por chamada.

#### Scenario: Habilitar

- **GIVEN** servico e unidade da org
- **WHEN** admin envia 2 clinicos
- **THEN** 200 e servico mostra os 2 na unidade

#### Scenario: Unidade de outra org

- **GIVEN** unidade de outra org
- **WHEN** admin envia `unitId` dela
- **THEN** 404 e nada muda

### Requirement: Consulta entre modulos

`Clinical.Catalog.Contracts` SHALL expor `ICatalogDirectory` para outros modulos. Consulta MUST rodar no tenant informado e nunca ver outra org. Servico inativo ou inexistente MUST voltar ausente.

#### Scenario: Duracao do servico

- **GIVEN** servico ativo de 45 min na org A
- **WHEN** Agenda pergunta por ele no tenant A
- **THEN** recebe duracao 45 e preco

#### Scenario: Clinico habilitado

- **GIVEN** clinico habilitado no servico na unidade U
- **WHEN** Agenda pergunta se esta habilitado em U
- **THEN** sim; em outra unidade ou outro tenant, nao

### Requirement: Isolamento entre organizacoes

Toda tabela do schema `catalog` MUST ter `tenant_id`, RLS ENABLE + FORCE e policy `tenant_isolation`. Org A MUST NOT ler nem alterar dado da org B por nenhum endpoint.

#### Scenario: Servico de outra org

- **GIVEN** servico da org B
- **WHEN** admin da org A faz GET, PUT, deactivate, activate ou clinicians nele
- **THEN** 404 e nada muda

#### Scenario: SQL cru como app

- **GIVEN** conexao `clinical_app` no tenant A
- **WHEN** consulta `catalog.services`
- **THEN** so linhas do tenant A
