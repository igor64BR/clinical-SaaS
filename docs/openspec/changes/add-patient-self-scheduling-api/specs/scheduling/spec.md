## ADDED Requirements

### Requirement: Politica de agenda da unidade

Cada unidade SHALL ter politica: modo do autoagendamento (confirmada ou aguardando confirmacao, padrao aguardando) e antecedencia minima em horas para paciente cancelar ou remarcar (0 a 168, padrao 24). So admin MUST editar. Politica MUST ficar isolada por tenant (RF-AGE-09).

#### Scenario: Unidade sem politica salva

- **GIVEN** unidade sem politica gravada
- **WHEN** admin le a politica
- **THEN** recebe aguardando confirmacao e 24 h

#### Scenario: Secretario tenta editar

- **GIVEN** secretario da unidade
- **WHEN** edita a politica
- **THEN** resposta 403 auditada

#### Scenario: Politica de outra organizacao

- **GIVEN** admin da org A
- **WHEN** le politica de unidade da org B
- **THEN** resposta 404

### Requirement: Autoagendamento do paciente

Paciente com cadastro ligado a conta SHALL marcar consulta escolhendo servico, unidade, clinico e horario livre (RF-AGE-08). Status inicial MUST seguir a politica da unidade (RF-AGE-09). Sobreposicao segue bloqueada.

#### Scenario: Unidade confirma direto

- **GIVEN** politica com modo confirmada
- **WHEN** paciente marca horario livre
- **THEN** consulta nasce confirmada

#### Scenario: Unidade exige confirmacao

- **GIVEN** politica com modo aguardando confirmacao
- **WHEN** paciente marca horario livre
- **THEN** consulta nasce aguardando confirmacao

#### Scenario: Conta sem cadastro de paciente

- **GIVEN** conta sem cadastro de paciente no tenant
- **WHEN** tenta marcar
- **THEN** resposta 403 auditada

#### Scenario: Paciente ve so as proprias consultas

- **GIVEN** consulta de outro paciente ou de outro tenant
- **WHEN** paciente lista ou abre
- **THEN** ela nao aparece e abrir responde 404

### Requirement: Paciente cancela ou remarca

Paciente SHALL cancelar ou remarcar a propria consulta so ate a antecedencia minima da unidade (RF-AGE-13). Remarcar MUST manter a mesma consulta, e a cobranca ligada acompanha (RF-AGE-22, RN-38). Fora do prazo MUST responder 422 com codigo `self-service-notice`.

#### Scenario: Cancela dentro do prazo

- **GIVEN** antecedencia 24 h e consulta daqui 48 h
- **WHEN** paciente cancela
- **THEN** consulta vira cancelada pelo paciente e horario libera

#### Scenario: Cancela fora do prazo

- **GIVEN** antecedencia 24 h e consulta daqui 2 h
- **WHEN** paciente cancela ou remarca
- **THEN** resposta 422 `self-service-notice`

#### Scenario: Remarcacao leva o pagamento

- **GIVEN** consulta paga daqui 48 h e antecedencia 24 h
- **WHEN** paciente remarca para horario livre
- **THEN** mesma consulta com novo horario e a cobranca segue ligada a ela
