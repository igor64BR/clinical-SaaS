## Context

Cliente gerado ja tem: `getApiSchedulingAppointments` (unitId, clinicianId?, from, to, includeCancelled?), get/post consulta, reschedule/confirm/cancel/complete/no-show, `getApiSchedulingAvailability` (unitId, clinicianId, serviceId, from, to -> slots + timeZone), working-hours GET/PUT, exceptions GET/POST/DELETE. Servicos e clinicos habilitados: `/api/catalog/services` e `/services/{id}/clinicians`. Pacientes: `PatientsService`.

## Decisoes

- D-90 (outbox/Redis): nao entram. Front nao precisa; back ja decidiu sem consumidor de evento. Concorrencia = constraint de exclusao no banco + 409 tratado na tela. Cache de disponibilidade = nao (lista curta, por clinico e dia).
- D-93: Agenda depois de Pacientes; esta change fecha a fatia interna. Ordem interna: servico + rotas -> calendario dia -> criar/detalhe -> semana/mes -> expediente/excecoes -> evidencia.
- D-96: estimativa ~1400-1800 linhas (calendario ~500, consulta ~450, expediente ~350, servico/rotas ~200, testes e2e ~300). Quebra planejada: PR A = servico, rotas, calendario dia/semana/mes, consulta (criar, detalhe, acoes); PR B = expediente e excecoes. Mesma change, tasks separadas.
- Paginacao: lista de consultas e por janela de datas (dia/semana/mes), sem cursor. Mes busca janela do mes inteiro.
- Filtro de status no front (contrato so tem `includeCancelled`); canceladas ocultas por padrao, chip para mostrar.
- `SchedulingService` (signals) embrulha cliente gerado; datas via `Intl` com `timeZone` da unidade, sem lib nova.
- Rotas: `/app/agenda?d=AAAA-MM-DD&v=dia|semana|mes&c=<clinico>`, `/app/agenda/nova`, `/app/agenda/:id`, `/app/agenda/expediente`. `/app/minha-agenda` = mesma pagina com `c` fixo.

## Gate 1 (aprovado 2026-12-22)

Aprovado: sim as 6 propostas. Item 1: criar `GET /api/scheduling/clinicians` (so id/nome, sem dado clinico, com permissao e teste isolamento A x B), PR de back antes das telas.

### Perguntas originais

1. Lista de clinicos para o filtro: nao ha endpoint de clinicos da unidade (so por servico). Proposta: delta pequeno no back `GET /api/scheduling/clinicians?unitId=` (id + nome, isolamento A x B), PR de back antes das telas. Alternativa: juntar clinicos de todos os servicos no front (N chamadas, perde clinico sem servico).
2. Item da consulta mostra hora, nome do paciente (social se houver), servico e selo de status. Sem dado clinico. Ok?
3. Visao mes: so numero de consultas por dia (bolinha), sem itens. Ok?
4. Cores de status: agendada neutro, confirmada verde, realizada azul-info, falta ambar, cancelada riscada cinza (5 status semanticos do DS).
5. Remarcar abre o mesmo seletor de horario livre do criar (sem arrastar).
6. Semana em 360 px: em vez de grade 7 colunas, lista agrupada por dia. Ok?

## Divergencias achadas no E2E (2026-12-23)

- Seletor de horario mandava `from`/`to` como instante UTC; API de disponibilidade pede data local (`date`, `to` inclusivo) e devolvia 400. Tela de marcar e remarcar quebrava. Corrigido: manda o dia escolhido nos dois campos; teste unitario do `SlotPicker` cobre o contrato.
- Outbox/Redis (D-90): agenda nao publica evento. Nada a validar ponta a ponta nesta change.
- Pendente fora do escopo: `agenda.page.scss` 182 B acima do budget de 4 kB (aviso de build); campo de hora nativo mostra AM/PM em navegador en.
