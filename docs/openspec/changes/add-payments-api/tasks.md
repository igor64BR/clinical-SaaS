## 1. Contratos e persistencia

- [ ] 1.1 Teste RED: RLS do schema `payments` como `clinical_app`; registro financeiro sem UPDATE/DELETE
- [ ] 1.2 `PaymentsDbContext`, migration (charges, payments, refunds, RLS, GRANTs), bundle no `migrate`
- [ ] 1.3 `IAppointmentDirectory` (Scheduling.Contracts) + impl
- [ ] 1.4 Permissoes `payments.read`/`payments.write` + `RolePermissionMap`

## 2. Dominio

- [ ] 2.1 Teste RED (unidade): saldo, parcial, excesso, estorno acima do pago, status derivado, consulta cancelada
- [ ] 2.2 `Charge` com pagamentos e estornos; valor congelado do catalogo

## 3. Endpoints

- [ ] 3.1 `GET /api/payments/appointments/{id}`
- [ ] 3.2 `POST /api/payments/appointments/{id}/payments`
- [ ] 3.3 `POST /api/payments/payments/{id}/refunds`
- [ ] 3.4 `GET /api/payments/ledger`

## 4. Fechamento

- [ ] 4.1 Isolamento A x B em todos os endpoints; `PolicyCoverageTests`; clinico 403
- [ ] 4.2 Seed de dev; OpenAPI + cliente TS; `openspec validate --all --strict`
