# fix-list-items-as-cards

## Por que

Igor (25/12, prints das listas de Organizacoes e Auditoria da plataforma): lista com linha e divisoria destoa da lista de Pacientes. Regra nova do DS: todo item de lista e cartao, igual Pacientes.

## O que muda

- Item de lista = cartao: `surface-raised`, raio `--app-radius-lg`, `--app-shadow-floating`, gap `--app-space-3` entre cartoes. Sem divisoria.
- `app-data-table` modo empilhado (< `md`): linhas viram cartoes. Cobre Organizacoes, Auditoria da plataforma, Unidades e Financeiro (extrato) no celular.
- Listas proprias viram cartao: Notificacoes, Suporte (dados cadastrais), itens do plano de tratamento, seletor de responsavel, seletor de organizacao.
- Tabela no desktop (>= `md`) segue tabela densa: tabela nao e lista de itens.
- Spec do DS e wireframes registram a regra.

## Impacto

- So front (estilo) e docs. Sem API, sem dado.
