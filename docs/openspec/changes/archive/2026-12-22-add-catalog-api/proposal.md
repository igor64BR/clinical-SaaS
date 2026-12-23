> Gate 1 aprovado (supervisor, por delegacao de Igor). Pre-requisito de `add-scheduling-api`.

## Why

Agenda precisa de servico agendavel: duracao define passo da grade, clinico habilitado define quem atende. Catalogo completo (RF-CAT-01..08) e grande. Esta change entrega so o minimo: nome, duracao, preco, clinicos habilitados por unidade (D-93, D-96).

## What Changes

- Modulo `Catalog` ganha DbContext, schema `catalog`, RLS ENABLE + FORCE em toda tabela, migration + bundle, passo no servico `migrate` do compose.
- Servico: nome, duracao em minutos (5 a 480), preco (>= 0), ativo/inativo. Nivel organizacao (tenant).
- Habilitacao: por servico e por unidade, lista de clinicos habilitados (`PUT` substitui a lista da unidade). Unidade MUST existir na org.
- Endpoints `/api/catalog/services`: listar, obter, criar, editar, desativar, reativar, definir clinicos.
- Permissoes novas: `catalog.read` (secretario, clinico, admin) e `catalog.manage` (admin). Dado de catalogo nao e clinico.
- `Clinical.Catalog.Contracts`: `ICatalogDirectory` para outros modulos (duracao do servico, clinico habilitado).
- Seed dev: servicos odontologicos nas 2 orgs, com clinicos habilitados.
- Isolamento A x B em todo endpoint. OpenAPI + cliente TS regenerados.

## Fora desta change

- Descricao, categoria, convenio, buffer, equipamentos, materiais (RF-CAT-04..07), ocultar (RF-CAT-02), desabilitar com justificativa e cancelamento de consultas (RF-CAT-08), catalogo padrao (RF-CAT-06), servico por unidade, tela (front), auditoria de escrita.
- Checar que o usuario habilitado tem papel clinico na unidade: Agenda MUST conferir ao agendar.

## Capabilities

### New Capabilities

- `service-catalog`: servico agendavel e clinicos habilitados.

### Modified Capabilities

- `identity-access`: catalogo de permissoes ganha `catalog.*`.

## Impact

- Requisitos: RF-CAT-01 (parcial), RF-CAT-03 (parcial, desativar), RNF-TEN-02.
- Decisoes: D-85, D-89, D-93, D-96.
