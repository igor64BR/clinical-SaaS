> Aguardando Gate 1.

## Why

D-93: depois de Prontuario+Odonto vem Financeiro/Pagamentos. Fatia inteira (gateway Asaas, Pix/cartao, webhook, estornos automaticos por politica, split, recibo, conciliacao) passa muito de ~1500 linhas e depende de conta/subconta Asaas que ainda nao existe. Quebra em cascata (D-96):

1. `add-payments-api` (esta): back-end do nucleo financeiro operado pela equipe, sem gateway. Cobranca por consulta, pagamento no balcao, estorno manual, extrato da unidade.
2. `add-payments-ui`: telas da equipe (pagamento na consulta, registrar no balcao, estornar, extrato do dia).
3. Changes futuras: porta de gateway + adaptador Asaas (RF-PAG-01/02/05/08), politica de estorno automatico (RF-PAG-06/15), reserva 10 min com pagamento antecipado (RF-AGE-12), recibo por e-mail (RF-PAG-09, depende de Notificacoes).

## What Changes

- Modulo `Payments` (esqueleto ja existe) ganha DbContext, schema `payments`, RLS ENABLE + FORCE em toda tabela, migration + bundle, passo no servico `migrate`.
- Cobranca (`charge`) por consulta: valor = preco do servico no `ICatalogDirectory` no momento da criacao (congelado; mudar preco depois nao altera). Criada sob demanda na primeira leitura/registro de pagamento da consulta. Valor em centavos (`long`), moeda BRL.
- Pagamento no balcao (RF-PAG-04, RN-16): secretario+ registra meio (`cash`, `card_machine_credit`, `card_machine_debit`, `pix_offline`), valor e observacao opcional. Permite parcial e varios pagamentos ate o total; acima do saldo = 422. Comprovante opcional: so campo texto (numero/NSU) nesta change; upload fica para depois.
- Estorno manual (RF-PAG-07, D-49, RN-16): secretario+ estorna total ou parcial de um pagamento, motivo obrigatorio, sem limite de valor alem do valor pago menos estornos. Registro manual (dinheiro devolvido fora do sistema).
- Status derivado da cobranca: `pending`, `partially_paid`, `paid`, `refunded`, `partially_refunded`. Consulta cancelada nao bloqueia estorno; bloqueia novo pagamento (422).
- Leitura: `GET /api/payments/appointments/{appointmentId}` (cobranca + pagamentos + estornos) e `GET /api/payments/ledger?unitId&from&to` (extrato da unidade ativa, janela max 31 dias, paginado, totais por meio). Itens sem dado clinico: paciente (id, nome), servico (nome), valores, meio, quem registrou.
- Permissoes novas: `payments.read` (secretario, admin), `payments.write` (secretario, admin; registra pagamento e estorno). Clinico NAO recebe (recomendado: financeiro e operacional, menor privilegio; reabrir se Igor quiser clinico vendo status). Rotas operam so na unidade ativa (outra unidade = 404).
- Dados da consulta vem de novo `IAppointmentDirectory` em `Scheduling.Contracts` (id, unidade, paciente, servico, status, inicio). Modulo so referencia `.Contracts`.
- Auditoria: pagamento e estorno guardam quem e quando; motivo de estorno obrigatorio. Imutaveis (sem UPDATE/DELETE de registro financeiro; correcao = estorno). 403 auditado pelo pipeline existente.
- Isolamento A x B em todo endpoint. Seed: algumas consultas da org 1 com pagamento. OpenAPI + cliente TS regenerados.

## Fora desta change

Gateway/Asaas, Pix QR, cartao online, webhook, split, estorno automatico por politica, retencao por falta, reserva 10 min, recibo por e-mail, conciliacao, NFS-e, boleto, convenio, orcamento parcelado (RF-PAG-10), status visivel ao paciente, tela (`add-payments-ui`).

## Capabilities

### New Capabilities

- `payments`: cobranca por consulta, pagamento no balcao, estorno manual, extrato.

### Modified Capabilities

- `identity-access`: catalogo ganha `payments.*`.
- `scheduling`: contrato `IAppointmentDirectory`.

## Impact

- Requisitos: RF-PAG-04, RF-PAG-07, RN-16, RNF-TEN-02 (parcial do PAG).
- Decisoes: D-49, D-85, D-90, D-93, D-96.
- Depende de `add-scheduling-api` e `add-catalog-api` (ja em main).
