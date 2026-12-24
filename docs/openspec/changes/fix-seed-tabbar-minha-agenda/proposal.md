# fix-seed-tabbar-minha-agenda

## Por que

Prints da PR #49: clinico abre consulta pela Minha agenda e a tab bar destaca Agenda (detalhe vive em /app/agenda/:id). Seed chama profissional de "Clinico Dev", ruim nos prints.

## O que muda

- Rota /app/minha-agenda/:id abre o mesmo detalhe da consulta. Minha agenda linka para ela; voltar retorna a Minha agenda. Tab Minha agenda fica ativa.
- Seed dev: clinico passa a se chamar "Dra. Camila Rocha" (login inalterado).

## Impacto

- Front: app.routes, agenda.page, appointment-detail.page.
- Back: so Clinical.DevSeed (dado de desenvolvimento). Sem API, sem migration.
