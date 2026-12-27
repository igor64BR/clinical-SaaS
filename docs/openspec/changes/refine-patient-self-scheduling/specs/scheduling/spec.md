## ADDED Requirements

### Requirement: Contato da unidade para o paciente

Rotas `/api/scheduling/me/appointments` SHALL trazer `unitName` e `unitPhone` da unidade da consulta (telefone, ou WhatsApp se vazio; nulo se nenhum). Resposta 422 `self-service-notice` MUST incluir `extensions.unitPhone`. Dado de unidade de outro tenant MUST NOT aparecer.

#### Scenario: Lista traz unidade

- **GIVEN** paciente com consulta em unidade com telefone
- **WHEN** lista as proprias consultas
- **THEN** cada consulta traz `unitName` e `unitPhone` da sua unidade

#### Scenario: Aviso de prazo traz telefone

- **GIVEN** consulta dentro da antecedencia minima
- **WHEN** paciente cancela ou remarca
- **THEN** 422 `self-service-notice` com `unitPhone` da unidade

#### Scenario: Outro tenant

- **GIVEN** pacientes de A e de B
- **WHEN** paciente de A lista consultas
- **THEN** nunca recebe nome ou telefone de unidade de B

### Requirement: Politica de qualquer unidade administrada

Admin SHALL ler e editar a politica de qualquer unidade ativa da organizacao onde tem papel admin, nao so da unidade ativa do token. Unidade sem papel admin do usuario, ou de outra organizacao, MUST responder 404.

#### Scenario: Admin edita outra unidade

- **GIVEN** admin das unidades 1 e 2, token na unidade 1
- **WHEN** edita a politica da unidade 2
- **THEN** politica da unidade 2 salva

#### Scenario: Unidade sem papel admin

- **GIVEN** admin so da unidade 1
- **WHEN** edita a politica da unidade 2
- **THEN** resposta 404

#### Scenario: Unidade de outra organizacao

- **GIVEN** admin da org A
- **WHEN** edita politica de unidade da org B
- **THEN** resposta 404 e nada muda

### Requirement: Marcar e remarcar respeitam a antecedencia

Paciente SHALL marcar ou remarcar so para horario que comeca depois de agora mais a antecedencia minima da unidade. Horario dentro da janela MUST responder 422 `self-service-notice` (mesma regra do cancelamento). Remarcacao pela equipe segue livre.

#### Scenario: Marca dentro da janela

- **GIVEN** antecedencia 168 h
- **WHEN** paciente marca horario daqui 48 h
- **THEN** resposta 422 `self-service-notice` e nada gravado

#### Scenario: Remarca para dentro da janela

- **GIVEN** consulta daqui 30 dias e antecedencia 168 h
- **WHEN** paciente remarca para daqui 48 h
- **THEN** resposta 422 `self-service-notice` e consulta fica no horario antigo
