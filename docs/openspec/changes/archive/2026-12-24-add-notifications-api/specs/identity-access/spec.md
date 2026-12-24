## ADDED Requirements

### Requirement: Permissao de notificacoes

Catalogo SHALL ter `notifications.read`, concedida a todo papel autenticado (paciente, secretario, clinico, admin). Leitura MUST se limitar as notificacoes da propria conta.

#### Scenario: Paciente le as proprias

- **GIVEN** paciente autenticado
- **WHEN** pede `GET /api/notifications`
- **THEN** resposta 200 so com notificacoes dele
