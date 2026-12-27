## ADDED Requirements

### Requirement: Slug da organizacao no contexto

`OrganizationDto` devolvido no login, na escolha de org e em `GET /api/me/context` SHALL incluir `slug` da org. Campo MUST vir so para orgs com vinculo do proprio usuario.

#### Scenario: Admin pede contexto

- **GIVEN** admin da org `clinica-sorriso`
- **WHEN** pede contexto
- **THEN** `organization.slug` = `clinica-sorriso`

#### Scenario: Isolamento A x B

- **GIVEN** usuario so da org A
- **WHEN** faz login
- **THEN** lista de orgs nao traz slug da org B
