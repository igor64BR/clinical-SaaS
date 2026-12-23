## 0. Back (se pergunta 1 aprovada)

- [x] 0.1 `GET /api/scheduling/clinicians` + isolamento A x B + OpenAPI/cliente (change `add-scheduling-clinicians`, PR #36)

## 1. Base (PR A)

- [x] 1.1 `SchedulingService` sobre cliente gerado + testes (fuso da unidade)
- [x] 1.2 Rotas, guards, destinos Agenda/Minha agenda + teste do menu

## 2. Calendario e consulta (PR A)

- [x] 2.1 Visao dia com estados (TDD)
- [x] 2.2 Visao semana (lista em 360, grade em 1280) e mes (contagem)
- [x] 2.3 Criar consulta com horario livre; 409 recarrega
- [x] 2.4 Detalhe com acoes validas por RN-01; cancelar com motivo; remarcar
- [x] 2.5 Textos em `pt-BR.json`

## 3. Expediente (PR B)

- [x] 3.1 Editar faixas semanais (admin qualquer, clinico proprio, secretario le)
- [x] 3.2 Excecoes: listar, criar, remover

## 4. Evidencia

- [x] 4.1 Playwright (`e2e/scheduling.spec.ts`): expediente -> horarios livres; secretario marca/remarca/cancela pela tela; conflito 409; clinico ve propria; org 2 nao ve (404)
- [x] 4.2 axe claro/escuro; prints 360/1280
- [x] 4.3 lint, test, build, `openspec validate --all --strict`
