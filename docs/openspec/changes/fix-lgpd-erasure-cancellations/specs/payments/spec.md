## ADDED Requirements

### Requirement: Estornos pendentes de cancelamento pela clinica

Toda consulta cancelada pela clinica (RN-12) com pago - estornado > 0 SHALL aparecer como estorno pendente da unidade. Sistema MUST NOT lancar estorno automatico: o estorno so existe quando a equipe registra em `POST /api/payments/payments/{id}/refunds`. `GET /api/payments/refunds/pending?unitId=` SHALL listar consulta, paciente, servico, valor devido e, por pagamento, meio original e valor estornavel (RN-13). `GET /api/payments/refunds/pending/count?unitId=` SHALL devolver o total. Exige `payments.read`; outra unidade ou org MUST dar 404.

#### Scenario: Cancelamento pela clinica com pagamento

- **GIVEN** consulta com R$ 50,00 pagos e R$ 10,00 ja estornados
- **WHEN** a clinica cancela a consulta
- **THEN** a lista mostra R$ 40,00 devidos, com o estornavel de cada pagamento no meio original, o contador vale 1 e nenhum estorno novo foi lancado

#### Scenario: Estorno registrado tira da lista

- **WHEN** a equipe estorna o valor devido de todos os pagamentos
- **THEN** a consulta sai da lista e o contador volta a 0

#### Scenario: Nao entra na lista

- **WHEN** o paciente cancela, ou a clinica cancela sem nada pago, ou a consulta paga segue ativa
- **THEN** a consulta nao aparece como estorno pendente

#### Scenario: Isolamento A x B

- **WHEN** equipe da org A consulta pendentes da unidade da org B
- **THEN** 404, e cada org so ve as proprias pendencias
