## ADDED Requirements

### Requirement: Permissoes de odontologia

Catalogo SHALL ganhar `dentistry.odontogram.read/write` e `dentistry.plan.read/write` so para clinico, e `dentistry.catalog.read` (clinico, secretario, admin) e `dentistry.catalog.write` (admin da unidade). Secretario, admin, super admin e paciente MUST NOT receber permissao de odontograma ou plano.

#### Scenario: Secretario sem odontograma

- **GIVEN** secretario da unidade
- **WHEN** pede o proprio contexto
- **THEN** sem `dentistry.odontogram.*` e `dentistry.plan.*`, com `dentistry.catalog.read`
