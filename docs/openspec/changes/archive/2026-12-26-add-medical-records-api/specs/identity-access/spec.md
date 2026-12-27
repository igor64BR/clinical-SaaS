## ADDED Requirements

### Requirement: Permissoes de prontuario

Catalogo SHALL ganhar `medical-records.read` e `medical-records.write`, so para clinico. Secretario, admin, super admin e paciente MUST NOT receber.

#### Scenario: Admin sem acesso clinico

- **GIVEN** admin da unidade
- **WHEN** pede o proprio contexto
- **THEN** nenhuma permissao `medical-records.*`
