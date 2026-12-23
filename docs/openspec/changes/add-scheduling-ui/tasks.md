## 0. Back (se pergunta 1 aprovada)

- [ ] 0.1 `GET /api/scheduling/clinicians` + isolamento A x B + OpenAPI/cliente

## 1. Base (PR A)

- [ ] 1.1 `SchedulingService` sobre cliente gerado + testes (fuso da unidade)
- [ ] 1.2 Rotas, guards, destinos Agenda/Minha agenda + teste do menu

## 2. Calendario e consulta (PR A)

- [ ] 2.1 Visao dia com estados (TDD)
- [ ] 2.2 Visao semana (lista em 360, grade em 1280) e mes (contagem)
- [ ] 2.3 Criar consulta com horario livre; 409 recarrega
- [ ] 2.4 Detalhe com acoes validas por RN-01; cancelar com motivo; remarcar
- [ ] 2.5 Textos em `pt-BR.json`

## 3. Expediente (PR B)

- [ ] 3.1 Editar faixas semanais (admin qualquer, clinico proprio, secretario le)
- [ ] 3.2 Excecoes: listar, criar, remover

## 4. Evidencia

- [ ] 4.1 Playwright: secretario marca/remarca/cancela; clinico so propria; conflito
- [ ] 4.2 axe claro/escuro; prints 360/1280
- [ ] 4.3 lint, test, build, `openspec validate --all --strict`
