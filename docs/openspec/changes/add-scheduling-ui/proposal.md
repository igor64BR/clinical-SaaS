> Rascunho. Aguarda Gate 1 (ver perguntas em design.md).

## Why

`add-scheduling-api` (PR #33) entregou back da agenda interna: expediente, excecoes, disponibilidade, consultas sem sobreposicao. Contrato fechado no cliente gerado. Falta tela. Sem tela, secretario nao marca consulta e clinico nao ve o dia (D-93: Agenda depois de Pacientes; D-96: back e tela em PRs separadas).

## What Changes

- Destino "Agenda" no shell (`scheduling.read`), tambem "Minha agenda" para clinico (mesma tela filtrada nele).
- Calendario: visao dia (padrao em 360 px), semana (padrao em 1280 px) e mes (so contagem por dia; toque abre o dia). Filtro por clinico e status. Navegar anterior/hoje/proximo; data e visao na URL.
- Criar consulta: paciente (busca do `PatientsService`), servico ativo, clinico habilitado, horario livre vindo de `GET /availability`, opcao "ja confirmada". Toque em lacuna livre do calendario pre-preenche clinico e horario.
- Detalhe da consulta (folha inferior em 360 px, painel em 1280 px): confirmar, remarcar (escolhe novo horario livre), cancelar com motivo, realizada, falta. So acoes validas pela RN-01 aparecem.
- Expediente do clinico: faixas semanais por dia (pausa = lacuna); excecoes por data (dia inteiro ou faixa, unidade ou clinico) com motivo. Admin edita qualquer clinico; clinico so o proprio; secretario so le.
- Conflito: 409 de sobreposicao vira aviso "Horario acabou de ser ocupado" + recarrega horarios livres; 409 de transicao recarrega a consulta.
- Estados: carregando (esqueleto), vazio ("Nenhuma consulta neste dia" + acao Nova consulta), erro com tentar de novo, sem expediente cadastrado.
- Fuso: tudo exibido no fuso da unidade (`timeZone` da disponibilidade), nao do aparelho; aviso discreto se diferente.
- Texto em `pt-BR.json`. 360 px primeiro; claro/escuro.
- Testes: Vitest (servico, calendario, formulario, maquina de acoes), Playwright contra compose + seed (secretario marca, remarca, cancela; clinico ve so o proprio; conflito simultaneo), axe.

## Fora desta change

- Calendario externo, autoagendamento do paciente, reserva com pagamento, notificacoes, arrastar para remarcar (ja fora em `add-scheduling-api`).
- Back-end, exceto o delta minimo da pergunta 1 do design (se aprovado vira PR de back separada antes das telas).

## Capabilities

### New Capabilities

- `scheduling-ui`: calendario dia/semana/mes, consulta, expediente e excecoes.

### Modified Capabilities

- `app-shell`: destinos Agenda e Minha agenda passam a `built`.

## Impact

- Requisitos: RF-AGE-01, RF-AGE-03, RF-AGE-07, RF-AGE-10, RF-AGE-11, RN-01.
- Decisoes: D-64, D-85, D-90, D-93, D-96, D-98.
- Codigo: `front-end/` (rotas, paginas, `SchedulingService`, i18n, e2e). Sem dependencia nova (calendario proprio, sem lib).
