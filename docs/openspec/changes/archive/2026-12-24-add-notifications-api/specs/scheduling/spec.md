## ADDED Requirements

### Requirement: Notificacao de consulta

Criar, remarcar e cancelar consulta SHALL enfileirar notificacao ao paciente e `agendaChanged` a unidade na mesma transacao.

#### Scenario: Remarcacao

- **GIVEN** consulta confirmada
- **WHEN** secretario remarca
- **THEN** outbox recebe aviso de remarcacao e lembretes novos
