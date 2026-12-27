## ADDED Requirements

### Requirement: Codigo fixo em conflito de convite

Todo 409 de convite SHALL levar `extensions.code` estavel. Cliente SHALL decidir pelo `code`, nunca pelo `title`.

#### Scenario: Conta paciente aceita convite

- **WHEN** e-mail do convite pertence a conta paciente
- **THEN** resposta 409 com `code = invitation-patient-account`
