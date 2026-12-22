## Why

Tela de pacientes precisa listar sem termo (recentes) e carregar sob demanda (lazy load). Hoje `q` vazio da 400 e paginacao e por numero de pagina com `total` (COUNT caro, pula itens se lista muda).

## What Changes

- `GET /api/patients` aceita `q` vazio ou ausente: lista pacientes da org, mais recentes primeiro (`coalesce(updated_at, created_at)` desc, `id` desc).
- Paginacao por cursor keyset: `cursor` opaco + `pageSize` (padrao 20, max 50, min 1). Resposta `{ items, nextCursor }`; `nextCursor` nulo = fim.
- Com termo: mesma busca de hoje, ordem `search_name`, `id`, tambem por cursor.
- **BREAKING (contrato):** sai `page`, `total` e `page` da resposta. Front ainda nao em producao (PR #27 adapta).
- Coluna gerada `activity_at` + indice `(tenant_id, activity_at desc, id desc)`.

## Impact

- Spec `patient-registry` (requirement Busca em um campo).
- Back: modulo Patients, migration nova. OpenAPI + cliente TS regenerados.
