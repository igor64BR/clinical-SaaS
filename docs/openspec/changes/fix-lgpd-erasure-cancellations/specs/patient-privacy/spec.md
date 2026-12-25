## MODIFIED Requirements

### Requirement: Eliminacao com guarda do prontuario

Admin SHALL resolver pedido `erasure` com `confirm=true` (sem ele MUST dar 400), anonimizando cadastro (nome, CPF, contatos, endereco, convenios, responsaveis, conta) e preservando prontuario, pagamentos e trilhas. Consultas futuras SHALL ser canceladas na mesma transacao, descartando lembretes e avisando a agenda, e MUST NOT avisar o paciente. Valor pago SHALL virar estorno pendente (RN-12), sem estorno automatico. Resposta SHALL citar base legal (RN-20).

#### Scenario: Falha no meio desfaz tudo

- **GIVEN** passo de cancelamento de consultas falha
- **WHEN** admin confirma eliminacao
- **THEN** cadastro, consultas e pedido ficam como antes

#### Scenario: Menor perde responsavel anonimizado

- **GIVEN** menor M com unico responsavel R
- **WHEN** R e anonimizado
- **THEN** vinculo M-R some e M fica `needs_guardian`

#### Scenario: Anonimizacao preserva prontuario

- **GIVEN** paciente com prontuario e consulta futura
- **WHEN** admin resolve exclusao com confirmacao
- **THEN** cadastro anonimizado, consulta futura cancelada, prontuario intacto

#### Scenario: Consulta futura paga na eliminacao

- **GIVEN** consulta futura com lembrete na fila e R$ 40,00 pagos
- **WHEN** admin resolve exclusao com confirmacao
- **THEN** lembrete descartado, nenhum `appointment.cancelled` para o paciente, `agenda.changed` da unidade, `payment.refund_due` de R$ 40,00 e nenhum estorno lancado
