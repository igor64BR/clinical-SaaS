## MODIFIED Requirements

### Requirement: Eliminacao com guarda do prontuario

Admin SHALL resolver pedido `erasure` com `confirm=true`. Sistema SHALL anonimizar cadastro (nome substituto, CPF, celular, e-mail, endereco e nome social apagados, convenios e responsaveis removidos, conta desvinculada), cancelar consultas futuras e preservar prontuario, pagamentos e trilhas. O cancelamento das consultas futuras SHALL descartar os lembretes 24h/2h e avisar a agenda da unidade na mesma transacao, e MUST NOT avisar o paciente (o contato e apagado a pedido dele). Dinheiro pago nessas consultas SHALL virar estorno pendente da equipe (RN-12), sem estorno automatico. Resposta SHALL citar base legal (RN-20). Sem `confirm` MUST dar 400.

#### Scenario: Anonimizacao preserva prontuario

- **GIVEN** paciente com prontuario e consulta futura
- **WHEN** admin resolve exclusao com confirmacao
- **THEN** cadastro anonimizado, consulta futura cancelada, prontuario intacto

#### Scenario: Consulta futura paga na eliminacao

- **GIVEN** consulta futura com lembrete na fila e R$ 40,00 pagos
- **WHEN** admin resolve exclusao com confirmacao
- **THEN** lembrete descartado, nenhum `appointment.cancelled` para o paciente, `agenda.changed` da unidade, `payment.refund_due` de R$ 40,00 e nenhum estorno lancado
