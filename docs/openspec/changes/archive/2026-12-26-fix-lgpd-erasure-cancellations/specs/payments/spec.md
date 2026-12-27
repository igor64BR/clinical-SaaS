## ADDED Requirements

### Requirement: Estornos pendentes de cancelamento pela clinica

Consulta cancelada pela clinica (RN-12) com pago - estornado > 0 SHALL ser estorno pendente da unidade; MUST NOT haver estorno automatico (so via `POST /api/payments/payments/{id}/refunds`). `GET /api/payments/refunds/pending?unitId=` SHALL listar paciente, servico, valor devido e meio/valor estornavel por pagamento (RN-13); `/pending/count` SHALL devolver o total. Exige `payments.read`; outra unidade ou org MUST dar 404.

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
