## 1. Modulo e persistencia

- [ ] 1.1 Teste RED (SQL como `clinical_app`): isolamento A x B nas tabelas `scheduling`
- [ ] 1.2 `SchedulingDbContext`, migration com RLS, `btree_gist`, exclusao por clinico, GRANTs; bundle no `migrate`

## 2. Expediente

- [ ] 2.1 Teste RED: faixas, excecoes, clinico so o proprio, secretario a unidade
- [ ] 2.2 Endpoints de expediente e excecoes

## 3. Disponibilidade

- [ ] 3.1 Teste RED: expediente - excecoes - consultas, fuso da unidade
- [ ] 3.2 `GET /scheduling/availability`

## 4. Consultas

- [ ] 4.1 Teste RED: criar, conflito 409, remarcar, cancelar, confirmar, realizada/falta, transicao invalida 409
- [ ] 4.2 Endpoints de consultas e listagem por janela

## 5. Fechamento

- [ ] 5.1 Isolamento A x B em todos os endpoints; `PolicyCoverageTests`
- [ ] 5.2 Seed de dev; OpenAPI + cliente TS; `openspec validate --all --strict`
