# organization-units Specification

## Purpose

Cadastro de unidades da organizacao pelo admin, com isolamento de tenant.

## Requirements

### Requirement: Cadastro de unidades pelo admin

Admin SHALL listar, criar, editar e inativar unidades da propria org (RF-ORG-02, RF-ORG-09). Campos: nome, endereco (CEP, logradouro, numero, complemento, bairro, cidade, UF), latitude/longitude opcionais, telefone, WhatsApp, fuso IANA, especialidade (`dentistry` no MVP). Inativar MUST NOT apagar. Unidade inativa MUST NOT ser escolhida como unidade ativa. Tenant SHALL vir do token, nunca do corpo (RNF-TEN-02).

#### Scenario: Admin cria unidade

- **GIVEN** admin da org A
- **WHEN** `POST /api/units` com dados validos
- **THEN** 201; unidade gravada com `tenant_id` = A

#### Scenario: Dado invalido

- **WHEN** admin envia fuso fora da base IANA, UF invalida ou telefone fora de E.164
- **THEN** 400 com erro por campo (ProblemDetails)

#### Scenario: Secretario e clinico

- **GIVEN** secretario ou clinico
- **WHEN** chama `GET /api/units`
- **THEN** recebe so unidades onde tem vinculo
- **AND** `POST`, `PUT` e inativacao respondem 403 auditado

#### Scenario: Isolamento de tenant

- **GIVEN** admin do tenant A e unidade do tenant B
- **WHEN** faz `GET`, `PUT` ou inativa a unidade de B pelo id
- **THEN** 404; unidade de B intacta

#### Scenario: Unidade inativa

- **GIVEN** unidade U2 inativada
- **WHEN** usuario com vinculo em U2 tenta `switch-unit` para U2
- **THEN** 403
