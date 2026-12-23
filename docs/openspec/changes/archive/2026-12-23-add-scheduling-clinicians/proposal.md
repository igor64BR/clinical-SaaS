# add-scheduling-clinicians

## Por que

Tela da agenda (add-scheduling-ui) precisa filtrar por clinico. Hoje so ha clinicos por servico. Gate 1 da add-scheduling-ui aprovou delta no back antes das telas.

## O que muda

- `GET /api/scheduling/clinicians?unitId=`: clinicos da unidade ativa, so id + nome, ordem por nome.
- Permissao `scheduling.read`. Unidade fora do token ou de outra org -> 404.
- Sem dado clinico. Teste isolamento A x B.
- `IMembershipDirectory.ListByRoleAsync` no contrato de Identity.

## Impacto

- Spec `scheduling`. OpenAPI + cliente TS regenerados.
