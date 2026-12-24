## ADDED Requirements

### Requirement: Permissoes financeiras

Catalogo SHALL ter `payments.read` e `payments.write`, concedidas a secretario e admin. Clinico, paciente e super admin MUST NOT receber.

#### Scenario: Clinico le extrato

- **GIVEN** clinico da unidade
- **WHEN** pede `GET /api/payments/ledger`
- **THEN** resposta 403
