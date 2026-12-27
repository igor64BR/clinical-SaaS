# Design: add-indicators-api

## Decisoes

- Escopo = unidade ativa (`uid` do token). Permissao e por unidade ativa (`IUserAccess`), entao somar unidades exigiria checar papel por unidade: fica para depois.
- Periodo em datas locais da unidade (`UnitSummary.TimeZone`). Semana comeca segunda. `previous` = mesmo tamanho imediatamente antes (custom: mesmo numero de dias).
- Receita pelo regime da consulta: soma do liquido (pago - estornado) das consultas `Completed` do periodo. Ticket = receita / realizadas (0 realizadas -> `null`).
- Agendadas = consultas com inicio no periodo, status != `Expired`.
- k<5 so na visao admin, com ou sem filtro; com filtro, suprime tambem se o resto da unidade tiver 1-4 pacientes (anti-diferenca). Secretario/clinico veem operacional da propria unidade (RF-IND-04), sem supressao.
- Papel efetivo: `units.manage` -> admin; senao `clinical-records.read` -> clinico; senao secretario. Multipapel pega o mais amplo.
- Preferencias: uma linha por (tenant, user). PUT faz upsert. Unidade nao salva (segue unidade ativa).
