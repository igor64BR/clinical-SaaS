## 1. Testes (RED)

- [x] 1.1 Lista sem termo: recentes primeiro (atualizado sobe), cursor ate o fim sem repetir
- [x] 1.2 pageSize padrao 20, max 50, invalido 400; cursor invalido 400
- [x] 1.3 Busca com termo paginada por cursor
- [x] 1.4 Isolamento A x B na lista sem termo

## 2. Implementacao

- [x] 2.1 Coluna gerada `activity_at` + indice, migration
- [x] 2.2 Endpoint com cursor keyset, contrato `PatientPage(items, nextCursor)`
- [x] 2.3 OpenAPI exportado + cliente TS regenerado
- [x] 2.4 Spec delta valida `--strict`, CI verde
