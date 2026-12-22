## Decisoes

- Keyset, nao offset: estavel com insercao concorrente, sem COUNT.
- Cursor = base64url de `<chave>|<id>`; chave = ticks UTC de `activity_at` (lista) ou `search_name` (busca). Cursor invalido ou de outro modo -> 400 `cursor`.
- `activity_at` coluna gerada STORED `coalesce(updated_at, created_at)`: ordem indexavel sem logica no app.
- Busca exata (CPF/celular) devolve no maximo poucos itens; mesma mecanica de cursor por `search_name`.
- Isolamento: RLS ja filtra; teste A x B na lista vazia.
