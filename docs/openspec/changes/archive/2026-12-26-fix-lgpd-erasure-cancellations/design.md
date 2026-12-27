# Design: fix-lgpd-erasure-cancellations

## Decisoes (Gate 1)

- Estorno e pendencia manual da equipe. Nada e estornado sozinho: o ledger so registra quando alguem confirma a devolucao em `POST /payments/{id}/refunds`.
- Vale para todo cancelamento pela clinica (RN-12): cancelamento manual e eliminacao LGPD.

## Pendencia derivada, sem tabela

"Estorno pendente" = consulta `CancelledByClinic` cuja cobranca tem pago - estornado > 0. Calculado na leitura:

1. Payments busca as cobrancas da unidade ativa com liquido > 0 (uma consulta com split de pagamentos/estornos).
2. Pergunta ao Scheduling, via `IAppointmentDirectory.FilterCancelledByClinicAsync` (lotes de 500 ids), quais dessas consultas a clinica cancelou.
3. Monta a lista com nome do paciente (`IPatientDirectory`), servico, valor devido e, por pagamento, o meio original e o quanto ainda da para estornar (RN-13).

Sem tabela nova, nao ha estado para dessincronizar: o item sai da lista quando o liquido chega a zero. Custo: a etapa 1 cresce com os pagamentos ativos da unidade. Aceitavel no volume de uma clinica; se crescer, a saida e um indice parcial ou uma visao materializada, sem mudar a API.

## API

- `GET /api/payments/refunds/pending?unitId=` -> `{ count, totalDueCents, items[] }`. Item: `chargeId, appointmentId, patientId, patientName, serviceName, dueCents, payments[{ paymentId, method, refundableCents }]`. Sem horario da consulta nem texto livre (motivo do cancelamento fica fora).
- `GET /api/payments/refunds/pending/count?unitId=` -> `{ count }`, para o contador do Extrato.
- Permissao `payments.read`; outra unidade/org -> 404 (mesmo padrao do ledger).

## Aviso a equipe

`AppointmentNotifications.OnCancelledAsync` ganha `notifyPatient` e, quando o status final e `CancelledByClinic` e `IRefundDirectory.NetPaidCentsAsync` > 0, enfileira `payment.refund_due` na mesma transacao do cancelamento: sem `patient_id`, `unit_id` da consulta, payload `appointmentId`, `unitId`, `amountCents` (RN-31), `dedup_key = refund_due:{appointmentId}`.

O dispatcher trata `payment.refund_due` como tempo real de equipe (igual `agenda.changed`): push `refundDue` no grupo da unidade com `{ unitId, appointmentId, amountCents }`. Sem e-mail e sem historico: o registro e a lista de pendentes.

`IRefundDirectory` mora em `Clinical.Payments.Contracts` (sem dependencias) e o Scheduling passa a referenciar esse contrato. Le em escopo proprio vinculado ao tenant (RLS), fora da transacao do Scheduling; so leitura, entao nao ha conflito.

## Eliminacao LGPD

`AppointmentErasureStep` cancela as consultas futuras em uma transacao propria do Scheduling e, para cada uma, chama `OnCancelledAsync(..., notifyPatient: false)`: descarta lembretes 24h/2h, publica `agenda.changed` no dia da consulta (fuso da unidade via `IUnitDirectory`) e gera `payment.refund_due` se houver dinheiro. O paciente nao recebe `appointment.cancelled`: foi ele quem pediu e o contato e apagado no mesmo fluxo.

## Fora do escopo

- Front (contador, lista, estorno pre-preenchido): card seguinte, mesma branch/PR.
- Cancelamento por desabilitacao de servico (D-80) ainda nao existe como fluxo; quando existir, deve usar `OnCancelledAsync` e herda a pendencia.
