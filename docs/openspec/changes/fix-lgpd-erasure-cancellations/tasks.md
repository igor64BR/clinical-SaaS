## 1. Testes (vermelho)

- [x] 1.1 Pendentes: cancelamento pela clinica com pagamento entra na lista e no contador, sem estorno automatico; sai apos estorno integral
- [x] 1.2 Nao entra: cancelamento pelo paciente, sem pagamento, consulta paga ativa
- [x] 1.3 Isolamento A x B em `/refunds/pending` e `/refunds/pending/count`
- [x] 1.4 Eliminacao: lembrete descartado, sem `appointment.cancelled` ao paciente, `agenda.changed`, `payment.refund_due` com valor, nenhum estorno

## 2. Back

- [x] 2.1 `IRefundDirectory` em `Payments.Contracts` + implementacao com escopo do tenant
- [x] 2.2 `IAppointmentDirectory.FilterCancelledByClinicAsync`
- [x] 2.3 `OnCancelledAsync` com `notifyPatient` e `payment.refund_due`
- [x] 2.4 `AppointmentErasureStep` em transacao com notificacoes, sem aviso ao paciente
- [x] 2.5 Dispatcher: `payment.refund_due` -> push `refundDue` no grupo da unidade
- [x] 2.6 `GET /api/payments/refunds/pending` e `/pending/count`; OpenAPI regenerado

## 3. Front

- [x] 3.1 Regenerar cliente da API
- [x] 3.2 Contador e lista de pendentes no Extrato (cards, 360/1280, claro/escuro)
- [x] 3.3 Estorno pre-preenchido a partir da pendencia
- [x] 3.4 Atualizar contador no evento `refundDue`

## 4. Entrega

- [ ] 4.1 Gate 2 com evidencias
- [ ] 4.2 CI verde, merge, arquivar change
