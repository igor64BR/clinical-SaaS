## ADDED Requirements

### Requirement: Isolamento da agenda

Toda tabela do schema `scheduling` SHALL ter `tenant_id` e RLS ENABLE + FORCE. Usuario de um tenant MUST NOT ler nem escrever agenda de outro.

#### Scenario: Consulta de outra organizacao

- **GIVEN** consulta C no tenant A
- **WHEN** secretario do tenant B pede `GET /scheduling/appointments/{C}`
- **THEN** resposta 404

### Requirement: Expediente do clinico

Expediente SHALL ser por clinico por unidade, com faixas semanais e excecoes por data. Clinico SHALL editar so o proprio; secretario e admin SHALL editar o da unidade.

#### Scenario: Clinico edita expediente de outro

- **GIVEN** clinico X e clinico Y na unidade U
- **WHEN** X altera expediente de Y
- **THEN** resposta 403

### Requirement: Disponibilidade interna

Disponibilidade SHALL ser expediente menos excecoes menos consultas ativas, no fuso da unidade.

#### Scenario: Horario ocupado some

- **GIVEN** expediente 08:00-12:00 e consulta 09:00-09:30
- **WHEN** equipe pede disponibilidade do dia
- **THEN** 09:00 nao aparece como livre

### Requirement: Consulta pela equipe

Equipe SHALL criar, remarcar, cancelar com motivo, confirmar e marcar realizada ou falta. Transicoes MUST seguir RN-01. Duas consultas ativas do mesmo clinico MUST NOT se sobrepor.

#### Scenario: Conflito de horario

- **GIVEN** consulta ativa do clinico X 09:00-09:30
- **WHEN** equipe cria outra para X 09:15-09:45
- **THEN** resposta 409

#### Scenario: Transicao invalida

- **GIVEN** consulta cancelada
- **WHEN** equipe marca realizada
- **THEN** resposta 409
