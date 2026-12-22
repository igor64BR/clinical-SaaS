## ADDED Requirements

### Requirement: Permissoes de pacientes

Catalogo SHALL ganhar `patients.read`, `patients.write` e `patients.change-document`, concedidas a secretario, clinico e admin. Paciente e super admin MUST NOT receber essas permissoes nesta change.

#### Scenario: Paciente sem acesso ao cadastro da equipe

- **GIVEN** usuario paciente autenticado
- **WHEN** pede `GET /patients?q=a`
- **THEN** resposta 403 auditada
