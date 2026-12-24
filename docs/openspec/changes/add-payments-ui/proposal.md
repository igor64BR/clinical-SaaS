## Why

D-93/D-96: `add-payments-api` (PR #64) entregou back-end financeiro sem gateway. Equipe ainda nao consegue usar: falta tela. Esta change fecha a fatia vertical E5.6 com telas da equipe (secretario, admin), mobile-first 360.

## What Changes

- Painel "Pagamento" no detalhe da consulta (agenda), so para quem tem `payments.read`: valor congelado, pago, saldo, status (chip), lista de pagamentos e estornos. Clinico nao ve painel (sem permissao, sem chamada a API).
- Acao "Registrar pagamento" (`payments.write`): folha inferior no 360 / dialogo no 1280. Campos: meio (segmentado: Dinheiro, Pix, Credito, Debito), valor (mascara BRL, padrao = saldo), comprovante opcional (texto), observacao opcional. Erro 422 (acima do saldo, consulta cancelada) em pt-BR no campo.
- Acao "Estornar" por pagamento: valor (padrao = disponivel), motivo obrigatorio, confirmacao antes de enviar.
- Pagina "Financeiro" no menu (permissao `payments.read`): extrato da unidade ativa, filtro de periodo (Hoje padrao, Ontem, 7 dias, personalizado ate 31 dias), totais por meio no topo, lista paginada (cartao no 360, `data-table` no 1280). Linha abre a consulta.
- Estados: carregando (skeleton), vazio, erro com tentar de novo. Toast apos registrar/estornar.
- Texto so em `pt-BR.json`. Cliente TS gerado (`src/app/api/generated`), sem edicao a mao.
- Testes: Vitest (componentes, permissao, mascara, erros 422) e E2E Playwright (secretaria registra parcial, quita, estorna; clinico nao ve painel nem menu). Prints 360/1280 claro/escuro no Gate 2.

## Fora desta change

Gateway/Asaas, Pix QR, recibo PDF/e-mail, upload de comprovante, exportacao CSV, status para paciente, alteracao de API (se faltar campo, vira change de API separada).

## Capabilities

### New Capabilities

- `payments-ui`: painel de pagamento da consulta, registrar, estornar, extrato.

## Impact

- Requisitos: RF-PAG-04, RF-PAG-07, RN-16.
- Decisoes: D-49, D-93, D-96.
- Depende de `add-payments-api` (em main, 5019174).
