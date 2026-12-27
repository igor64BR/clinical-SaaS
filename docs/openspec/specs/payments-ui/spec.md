# payments-ui Specification

## Purpose

Telas de Pagamentos: painel na consulta (registrar, estornar), pagina Financeiro com filtro ate 31 dias. Visivel so com payments.read; clinico nao ve painel nem menu.

## Requirements

### Requirement: Painel de pagamento na consulta

Detalhe da consulta SHALL mostrar painel Pagamento (valor, pago, saldo, status, pagamentos, estornos) so para usuario com `payments.read`. Sem permissao SHALL NOT renderizar painel nem chamar API de pagamentos.

#### Scenario: Secretaria ve painel

- **GIVEN** secretaria logada e consulta de R$ 200,00 sem pagamento
- **WHEN** abre detalhe da consulta
- **THEN** ve "Pendente" e saldo R$ 200,00

#### Scenario: Clinico nao ve

- **GIVEN** clinico logado
- **WHEN** abre detalhe da consulta
- **THEN** painel Pagamento nao aparece e nenhuma chamada a `/api/payments` ocorre

### Requirement: Registrar pagamento

Usuario com `payments.write` SHALL registrar pagamento com meio, valor (padrao saldo), comprovante e observacao opcionais. Erro 422 SHALL aparecer em pt-BR sem perder dados digitados.

#### Scenario: Parcial

- **GIVEN** saldo R$ 200,00
- **WHEN** registra R$ 50,00 em dinheiro
- **THEN** status vira "Parcial" e saldo R$ 150,00

#### Scenario: Acima do saldo

- **GIVEN** saldo R$ 150,00
- **WHEN** tenta registrar R$ 300,00
- **THEN** ve mensagem de valor acima do saldo e formulario continua preenchido

### Requirement: Estornar pagamento

Usuario com `payments.write` SHALL estornar pagamento total ou parcial com motivo obrigatorio, apos confirmacao.

#### Scenario: Motivo obrigatorio

- **GIVEN** pagamento de R$ 50,00
- **WHEN** tenta estornar sem motivo
- **THEN** botao confirmar fica bloqueado e campo mostra erro

### Requirement: Extrato da unidade

Pagina Financeiro SHALL listar lancamentos da unidade ativa no periodo (padrao Hoje, max 31 dias) com totais por meio. Item SHALL NOT mostrar dado clinico.

#### Scenario: Periodo longo

- **GIVEN** periodo personalizado de 40 dias
- **WHEN** usuario aplica
- **THEN** ve aviso de limite de 31 dias e consulta nao e enviada

#### Scenario: Menu por permissao

- **GIVEN** clinico logado
- **WHEN** abre menu
- **THEN** item Financeiro nao aparece

### Requirement: Estornos pendentes no Extrato

Extrato da unidade SHALL mostrar o contador de estornos pendentes (`/refunds/pending/count`) e, ao abrir, a lista (`/refunds/pending`) em cards (DS). Cada item SHALL levar ao estorno ja preenchido: valor estornavel de cada pagamento, no meio original, com motivo sugerido. O aviso `refundDue` em tempo real SHALL atualizar o contador. Textos em pt-BR via i18n; layout 360 e 1280.

#### Scenario: Estornar a partir da pendencia

- **WHEN** secretario abre um estorno pendente e confirma
- **THEN** o estorno e registrado, o item sai da lista e o contador diminui
