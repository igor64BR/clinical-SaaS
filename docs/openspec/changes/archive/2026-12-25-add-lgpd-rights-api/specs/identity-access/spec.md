## ADDED Requirements

### Requirement: Permissoes de privacidade do titular

Catalogo SHALL ganhar `privacy-requests.manage` (secretario, admin) e `privacy.erase` (so admin). Policy `privacy.self` SHALL exigir conta com paciente vinculado na org ativa. Clinico e super admin MUST NOT receber permissao nova.

#### Scenario: Secretario tenta anonimizar

- **GIVEN** secretario da unidade
- **WHEN** resolve pedido de exclusao
- **THEN** 403 e negativa auditada

#### Scenario: Conta sem paciente vinculado

- **GIVEN** conta sem paciente vinculado na org ativa
- **WHEN** chama `/api/me/privacy`
- **THEN** 403
