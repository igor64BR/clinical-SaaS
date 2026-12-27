## ADDED Requirements

### Requirement: Minhas consultas do paciente

Paciente SHALL ver as proprias consultas, proximas e passadas, no fuso da unidade, com servico, clinico, unidade e status. Tela MUST NOT mostrar dado clinico nem consulta de outro paciente.

#### Scenario: Paciente sem consultas

- **GIVEN** paciente ligado sem consulta
- **WHEN** abre Minhas consultas
- **THEN** mostra "Voce ainda nao tem consultas" e acao Nova consulta

#### Scenario: Conta sem cadastro ligado

- **GIVEN** conta de paciente sem cadastro no tenant
- **WHEN** abre Minhas consultas
- **THEN** API responde 403 e tela pede para falar com a clinica

### Requirement: Paciente marca consulta

Paciente SHALL marcar escolhendo servico, unidade, clinico e horario livre de `/me/availability`, com revisao antes de confirmar. Resultado MUST dizer se ficou confirmada ou aguardando confirmacao. Conflito 409 MUST avisar e recarregar horarios.

#### Scenario: Unidade exige confirmacao

- **GIVEN** politica aguardando confirmacao
- **WHEN** paciente confirma horario livre
- **THEN** tela diz que a clinica vai confirmar

#### Scenario: Horario tomado no meio

- **GIVEN** horario some antes de confirmar
- **WHEN** API responde 409
- **THEN** aviso e lista de horarios recarregada

### Requirement: Paciente cancela ou remarca pela tela

Paciente SHALL cancelar (com confirmacao) ou remarcar consulta futura. Remarcar MUST avisar que o pagamento acompanha a consulta. Resposta 422 `self-service-notice` MUST mostrar aviso de prazo, esconder cancelar/remarcar e oferecer so contato com a clinica.

#### Scenario: Fora do prazo

- **GIVEN** consulta dentro da antecedencia minima
- **WHEN** paciente tenta cancelar
- **THEN** aviso "fale com a clinica" e acoes de mudar somem

#### Scenario: Remarca dentro do prazo

- **GIVEN** consulta daqui 48 h e antecedencia 24 h
- **WHEN** paciente escolhe novo horario livre
- **THEN** consulta mostra novo horario e mesmo status de pagamento

### Requirement: Politica de agenda na tela da unidade

Admin com `units.manage` SHALL editar modo do autoagendamento e antecedencia minima (0 a 168 h) da unidade. Fora da faixa MUST bloquear salvar com mensagem no campo. Sem permissao MUST NOT ver a tela.

#### Scenario: Antecedencia invalida

- **GIVEN** admin digita 200
- **WHEN** tenta salvar
- **THEN** campo mostra "Use de 0 a 168 horas" e nada e enviado

#### Scenario: Secretario

- **GIVEN** secretario da unidade
- **WHEN** navega pela unidade
- **THEN** nao ve Politica de agenda
