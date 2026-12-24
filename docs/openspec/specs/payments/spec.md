# payments Specification

## Purpose

Modulo Pagamentos (financeiro basico, sem gateway): lancamento por consulta, pagamento parcial ou total, estorno, saldo e status derivados. So secretaria e admin da unidade leem e gravam. RLS por tenant, todo 403 auditado.

## Requirements

### Requirement: Isolamento financeiro

Toda tabela do schema `payments` SHALL ter `tenant_id` e RLS ENABLE + FORCE. Usuario de um tenant MUST NOT ler nem escrever cobranca de outro. Rota MUST operar so na unidade ativa do token.

#### Scenario: Cobranca de outra organizacao

- **GIVEN** consulta C no tenant A
- **WHEN** secretario do tenant B pede `GET /api/payments/appointments/{C}`
- **THEN** resposta 404

### Requirement: Cobranca por consulta

Cada consulta SHALL ter no maximo uma cobranca, criada sob demanda, com valor em centavos igual ao preco do servico no momento da criacao. Mudanca posterior de preco MUST NOT alterar cobranca existente. Status SHALL ser derivado: `pending`, `partially_paid`, `paid`, `partially_refunded`, `refunded`.

#### Scenario: Preco muda depois

- **GIVEN** cobranca de R$ 150,00 criada para consulta C
- **WHEN** admin altera preco do servico para R$ 200,00
- **THEN** cobranca de C segue R$ 150,00

### Requirement: Pagamento no balcao

Secretario e admin SHALL registrar pagamento com meio (`cash`, `card_machine_credit`, `card_machine_debit`, `pix_offline`), valor positivo e observacao opcional. Soma dos pagamentos liquidos MUST NOT passar do valor da cobranca. Consulta cancelada ou expirada MUST NOT receber pagamento novo. Registro financeiro SHALL ser imutavel.

#### Scenario: Pagamento parcial

- **GIVEN** cobranca de R$ 150,00 sem pagamento
- **WHEN** secretario registra R$ 50,00 em dinheiro
- **THEN** status `partially_paid` e saldo R$ 100,00

#### Scenario: Valor acima do saldo

- **GIVEN** cobranca com saldo R$ 100,00
- **WHEN** secretario registra R$ 120,00
- **THEN** resposta 422

#### Scenario: Clinico tenta registrar

- **GIVEN** clinico da unidade
- **WHEN** envia `POST /api/payments/appointments/{C}/payments`
- **THEN** resposta 403 auditada

### Requirement: Estorno manual

Secretario e admin SHALL estornar pagamento, total ou parcial, com motivo obrigatorio. Soma de estornos MUST NOT passar do valor do pagamento. Estorno SHALL guardar quem e quando. Consulta cancelada SHALL aceitar estorno.

#### Scenario: Estorno sem motivo

- **WHEN** secretario estorna sem motivo
- **THEN** resposta 422

#### Scenario: Estorno total

- **GIVEN** cobranca paga com um pagamento de R$ 150,00
- **WHEN** secretario estorna R$ 150,00 com motivo
- **THEN** status `refunded`

### Requirement: Extrato da unidade

`GET /api/payments/ledger` SHALL listar pagamentos e estornos da unidade ativa numa janela de no maximo 31 dias, paginado, com totais por meio. Item MUST NOT conter dado clinico.

#### Scenario: Janela grande

- **WHEN** secretario pede extrato de 40 dias
- **THEN** resposta 400
