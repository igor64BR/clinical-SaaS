# patient-registry Specification

## Purpose

Cadastro de paciente por organizacao: CPF e celular cifrados com blind index, CPF unico na org, busca em um campo, responsavel legal de menor e auditoria de escrita, com isolamento por tenant.

## Requirements

### Requirement: Paciente por organizacao

Paciente SHALL existir por tenant (D-05), em `patients.patients` com `tenant_id` e RLS ENABLE + FORCE. Usuario de um tenant MUST NOT ler nem escrever paciente de outro (D-89).

#### Scenario: Isolamento entre organizacoes

- **GIVEN** paciente P no tenant A
- **WHEN** secretario do tenant B pede `GET /patients/{P}`
- **THEN** resposta 404

### Requirement: Cadastro pela equipe

Secretario, clinico e admin SHALL cadastrar e editar paciente com nome, CPF, data de nascimento, e-mail e celular (RF-PAC-02). Troca de CPF SHALL exigir `patients.change-document` e gerar evento de auditoria sem o valor (RF-PAC-04, RNF-SEG-08).

#### Scenario: Cadastro valido

- **GIVEN** secretario com unidade ativa
- **WHEN** envia `POST /patients` com dados validos
- **THEN** resposta 201 com id do paciente

### Requirement: CPF unico na organizacao

CPF SHALL ser cifrado no campo e ter blind index HMAC por tenant (RNF-SEG-02, RNF-SEG-10). Segundo cadastro com mesmo CPF na org MUST falhar (RF-PAC-09).

#### Scenario: CPF duplicado

- **GIVEN** paciente com CPF X no tenant A
- **WHEN** equipe do tenant A cadastra outro com CPF X
- **THEN** resposta 409 ProblemDetails sem eco do CPF

#### Scenario: Mesmo CPF em outra organizacao

- **GIVEN** paciente com CPF X no tenant A
- **WHEN** equipe do tenant B cadastra CPF X
- **THEN** resposta 201

### Requirement: Busca em um campo

`GET /patients?q=` SHALL buscar CPF e celular por igualdade no blind index e nome por similaridade sem acento (RF-PAC-08). Resultado SHALL ser paginado.

#### Scenario: Busca por nome sem acento

- **GIVEN** paciente "Joao Conceicao" grafado com acento
- **WHEN** clinico busca `q=joao concei`
- **THEN** paciente aparece no resultado

### Requirement: Responsavel legal

Paciente menor de 18 anos SHALL ter responsavel legal da mesma org vinculado no cadastro pela equipe (RF-PAC-03, RN-37, D-45). Vinculo SHALL nascer `pending_document` e passar a `verified` quando secretario conferir documento.

#### Scenario: Menor sem responsavel

- **GIVEN** data de nascimento com menos de 18 anos
- **WHEN** equipe cadastra sem responsavel
- **THEN** resposta 400

#### Scenario: Responsavel de outra organizacao

- **GIVEN** responsavel R no tenant B
- **WHEN** equipe do tenant A vincula R a paciente do A
- **THEN** resposta 404
