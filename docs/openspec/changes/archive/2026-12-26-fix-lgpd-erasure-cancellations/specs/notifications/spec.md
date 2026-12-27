## ADDED Requirements

### Requirement: Aviso de estorno devido a equipe

Cancelamento pela clinica com pago - estornado > 0 SHALL enfileirar `payment.refund_due` na mesma transacao, sem paciente, com `unit_id` e payload so com `appointmentId`, `unitId` e `amountCents` (RN-31). Dispatcher SHALL publicar `refundDue` em tempo real so no grupo da unidade, sem e-mail e sem historico. Sem dinheiro retido MUST NOT gerar o aviso.

#### Scenario: Aviso sem dado do paciente

- **WHEN** a clinica cancela consulta com R$ 40,00 retidos
- **THEN** outbox tem `payment.refund_due` sem `patient_id` com `amountCents = 4000`

#### Scenario: Sem pagamento

- **WHEN** a clinica cancela consulta sem pagamento
- **THEN** nenhum `payment.refund_due`
