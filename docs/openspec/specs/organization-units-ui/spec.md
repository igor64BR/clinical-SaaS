# organization-units-ui Specification

## Purpose

Telas de unidades para o admin: lista, criacao e edicao, com acesso negado para os demais papeis.

## Requirements

### Requirement: Telas de unidades

Admin SHALL listar, criar, editar e inativar unidades (W-ORG-01, W-ORG-02, RF-ORG-02, RF-ORG-09). Formulario MUST validar como o back e mostrar erro por campo vindo do ProblemDetails. Inativar SHALL pedir confirmacao. Layout mobile-first 360 px.

#### Scenario: Criar unidade

- **GIVEN** admin
- **WHEN** preenche dados validos e salva
- **THEN** volta a lista com a unidade nova e aviso de sucesso

#### Scenario: Erro do servidor por campo

- **WHEN** back responde 400 com erro em `timeZone`
- **THEN** erro aparece abaixo do campo fuso; demais campos preservados

#### Scenario: Inativar

- **WHEN** admin inativa unidade e confirma
- **THEN** unidade marcada inativa na lista; some do seletor de unidade
