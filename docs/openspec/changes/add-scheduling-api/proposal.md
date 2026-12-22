> Rascunho para Gate 1. Itens com (?) viram perguntas do Gate.

## Why

D-93: depois de Pacientes vem Agenda. Fatia inteira (expediente, disponibilidade, consultas, calendario externo, autoagendamento, pagamento) passa muito de ~1500 linhas. Quebra em cascata (D-96): esta change entrega back-end do nucleo interno operado pela equipe; `add-scheduling-ui` entrega telas dia/lista; calendario externo, autoagendamento e reserva com pagamento vem em changes proprias depois.

## What Changes

- Modulo `Scheduling` (esqueleto ja existe) ganha DbContext, schema `scheduling`, RLS ENABLE + FORCE em toda tabela.
- Expediente por clinico por unidade (RF-AGE-01): faixas semanais (dia, inicio, fim), pausa = lacuna entre faixas, excecoes por data (folga/feriado, dia inteiro ou faixa). Fuso da unidade (America/Sao_Paulo padrao). (?) feriado por unidade x por clinico.
- Servico agendavel: (?) A) change previa `add-catalog-api` minima (nome, duracao, preco, clinicos habilitados) — recomendado; B) consulta guarda so duracao livre ate Catalogo existir.
- Disponibilidade interna (RF-AGE-03 sem calendario externo, RF-AGE-07): `GET /scheduling/availability?unitId&clinicianId&serviceId&from&to` = expediente - excecoes - consultas ativas. Passo de grade = duracao do servico. (?) grade fixa de 15 min.
- Consulta (RF-AGE-10, RF-AGE-14): equipe cria, remarca, cancela (`cancelada_clinica`/`cancelada_paciente` com motivo), confirma, marca realizada/falta. Estados e transicoes de RN-01 numa maquina de estado de dominio; estados de pagamento/expiracao existem no enum mas nenhuma rota os produz nesta change.
- Sem conflito: constraint de exclusao Postgres (`btree_gist`, `tstzrange`) por clinico em consultas ativas. Conflito -> 409.
- Visao (RF-AGE-11 dados): `GET /scheduling/appointments?unitId&clinicianId&from&to` paginada por janela de tempo; itens sem dado clinico (paciente: id, nome, celular para Ligar/WhatsApp RF-PAC-18).
- Clinico edita o proprio expediente; secretario e admin editam o da unidade (matriz linha 77). Permissoes novas: `scheduling.read`, `scheduling.write`, `scheduling.manage-hours`.
- Auditoria de escrita em `audit` sem dado pessoal. Outbox/Redis: nao entram (nenhum consumidor ainda, D-90).
- Isolamento A x B em todo endpoint. Seed: expediente e consultas nas 2 orgs. OpenAPI + cliente TS regenerados.

## Fora desta change

- Calendario externo Google/Microsoft (RF-AGE-02/04/05/06), autoagendamento (RF-AGE-08/09/13), reserva 10 min e pagamento (RF-AGE-12/22), expiracao automatica (RF-AGE-23), faltas/bloqueio (RF-AGE-21), reverter realizada/falta (RF-AGE-20), opcionais (RF-AGE-15..19), notificacoes.

## Capabilities

### New Capabilities

- `scheduling`: expediente, disponibilidade interna, consultas pela equipe.

### Modified Capabilities

- `identity-access`: catalogo ganha `scheduling.*`.

## Impact

- Requisitos: RF-AGE-01, RF-AGE-03 (parcial), RF-AGE-07, RF-AGE-10, RF-AGE-11 (dados), RF-AGE-14, RN-01 (parcial), RNF-TEN-02.
- Decisoes: D-85, D-89, D-90, D-93, D-96.
- Extensao Postgres `btree_gist` via migration.
