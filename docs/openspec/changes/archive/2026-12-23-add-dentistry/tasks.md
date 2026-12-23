## PR A - back (2 PRs em cascata: `feat/add-dentistry-odontogram-api`, depois `feat/add-dentistry-plan-api`)

> PR A1 (contratos, dados, catalogo, odontograma): 1.x, 2.1, 2.2, 3.1-3.3, 4.3. PR A2 (plano): 2.3 plano semeado, 3.4, 3.5 do plano, 4.1/4.2/4.4 do plano, 5.1. Seeder de catalogo padrao e odontograma do seed entram em A1; criar unidade nao semeia catalogo ainda (sem hook entre modulos; follow-up).

### 1. Contratos

- [x] 1.1 `IClinicalScopeGuard` em `MedicalRecords.Contracts`; `MedicalRecordAccess` implementa com `resource` parametro; prontuario migra sem mudar comportamento (testes atuais verdes)
- [x] 1.2 `IEvolutionDirectory.BelongsToAsync` em `MedicalRecords.Contracts`
- [x] 1.3 Permissoes `dentistry.read/write/catalog.manage` + `RolePermissionMap`

### 2. Dados

- [x] 2.1 DbContext + schema `dentistry`: Procedure, OdontogramEntry, TreatmentPlan, TreatmentPlanItem; RLS ENABLE+FORCE; GRANT SELECT/INSERT em entries
- [x] 2.2 Migration + bundle + passo `migrate`
- [x] 2.3 Seeder de catalogo padrao (unidade odonto) + DevSeed (odontograma e plano do paciente seed)

### 3. API (TDD)

- [x] 3.1 Legenda e validacao FDI/faces
- [x] 3.2 Odontograma: GET (atual, `at`, denticao, projecao do plano), historico do dente, POST lote, void
- [x] 3.3 Catalogo: GET, POST, PUT (desativar)
- [x] 3.4 Plano: versoes, detalhe, criar (`basedOn`), PUT itens com `If-Match`, ativar; baixa por lancamento realizado
- [x] 3.5 Auditoria de acesso e 403 duplo em toda rota clinica

### 4. Testes

- [x] 4.1 Isolamento A x B em todo endpoint
- [x] 4.2 Matriz de papeis (secretario, admin, superadmin, paciente, clinico fora de escopo)
- [x] 4.3 Append-only: UPDATE/DELETE negado no banco
- [x] 4.4 PolicyCoverageTests e ArchitectureTests (nucleo nao referencia Dentistry)

### 5. Fechamento PR A

- [x] 5.1 OpenAPI + cliente TS regenerados, CI verde, merge

## PR B - telas (`feat/add-dentistry-ui`)

### 6. Front

- [x] 6.1 Servico Odonto sobre cliente gerado; aba Odonto na ficha com guarda de permissao
- [x] 6.2 Odontograma SVG por quadrante, denticao, legenda, folha do dente com historico
- [x] 6.3 Modo lista acessivel
- [x] 6.4 Salvar lote com folha de evolucao; erro mantem pendentes
- [x] 6.5 Seletor "ver em" somente leitura
- [x] 6.6 Tela de plano: versoes, etapas, itens, total, editar/ativar, nova versao
- [x] 6.7 i18n pt-BR, testes Vitest, axe (odontograma na PR B1, plano na PR B2)

### 7. Fechamento PR B

- [x] 7.1 E2E Playwright: clinico marca carie, salva com evolucao, monta e ativa plano, ve historico
- [x] 7.2 Prints 360/1280, Gate 2, CI verde, merge (arquivar change em PR propria)

## 8. Follow-ups (fora)

- [ ] 8.1 Orcamento/aprovacao/pendentes (RF-ODO-06..08) com E5.6
- [ ] 8.2 Tela de gestao do catalogo
- [ ] 8.3 Legenda validada por dentista parceiro (junto de P-05)
