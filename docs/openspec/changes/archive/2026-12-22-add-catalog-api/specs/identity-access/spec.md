## ADDED Requirements

### Requirement: Permissoes de catalogo

Catalogo SHALL ganhar `catalog.read`, concedida a secretario, clinico e admin, e `catalog.manage`, concedida so a admin. Paciente e super admin MUST NOT receber essas permissoes.

#### Scenario: Clinico nao gerencia

- **GIVEN** clinico autenticado
- **WHEN** chama `PUT /api/catalog/services/{id}`
- **THEN** resposta 403 auditada
