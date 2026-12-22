## ADDED Requirements

### Requirement: Permissoes de agenda

Catalogo SHALL ganhar `scheduling.read`, `scheduling.write` e `scheduling.manage-hours` para secretario, clinico e admin. Paciente e super admin MUST NOT receber nesta change.

#### Scenario: Paciente sem acesso a agenda da equipe

- **GIVEN** usuario paciente autenticado
- **WHEN** pede `GET /scheduling/appointments`
- **THEN** resposta 403 auditada
