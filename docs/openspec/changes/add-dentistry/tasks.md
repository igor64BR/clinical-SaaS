## PR A - back (`feat/add-dentistry-api`)

### 1. Contratos

- [ ] 1.1 `IClinicalScopeGuard` em `MedicalRecords.Contracts`; `MedicalRecordAccess` implementa com `resource` parametro; prontuario migra sem mudar comportamento (testes atuais verdes)
- [ ] 1.2 `IEvolutionDirectory.BelongsToAsync` em `MedicalRecords.Contracts`
- [ ] 1.3 Permissoes `dentistry.read/write/catalog.manage` + `RolePermissionMap`

### 2. Dados

- [ ] 2.1 DbContext + schema `dentistry`: Procedure, OdontogramEntry, TreatmentPlan, TreatmentPlanItem; RLS ENABLE+FORCE; GRANT SELECT/INSERT em entries
- [ ] 2.2 Migration + bundle + passo `migrate`
- [ ] 2.3 Seeder de catalogo padrao (unidade odonto) + DevSeed (odontograma e plano do paciente seed)

### 3. API (TDD)

- [ ] 3.1 Legenda e validacao FDI/faces
- [ ] 3.2 Odontograma: GET (atual, `at`, denticao, projecao do plano), historico do dente, POST lote, void
- [ ] 3.3 Catalogo: GET, POST, PUT (desativar)
- [ ] 3.4 Plano: versoes, detalhe, criar (`basedOn`), PUT itens com `If-Match`, ativar; baixa por lancamento realizado
- [ ] 3.5 Auditoria de acesso e 403 duplo em toda rota clinica

### 4. Testes

- [ ] 4.1 Isolamento A x B em todo endpoint
- [ ] 4.2 Matriz de papeis (secretario, admin, superadmin, paciente, clinico fora de escopo)
- [ ] 4.3 Append-only: UPDATE/DELETE negado no banco
- [ ] 4.4 PolicyCoverageTests e ArchitectureTests (nucleo nao referencia Dentistry)

### 5. Fechamento PR A

- [ ] 5.1 OpenAPI + cliente TS regenerados, CI verde, merge

## PR B - telas (`feat/add-dentistry-ui`)

### 6. Front

- [ ] 6.1 Servico Odonto sobre cliente gerado; aba Odonto na ficha com guarda de permissao
- [ ] 6.2 Odontograma SVG por quadrante, denticao, legenda, folha do dente com historico
- [ ] 6.3 Modo lista acessivel
- [ ] 6.4 Salvar lote com folha de evolucao; erro mantem pendentes
- [ ] 6.5 Seletor "ver em" somente leitura
- [ ] 6.6 Tela de plano: versoes, etapas, itens, total, editar/ativar, nova versao
- [ ] 6.7 i18n pt-BR, testes Vitest, axe

### 7. Fechamento PR B

- [ ] 7.1 E2E Playwright: clinico marca carie, salva com evolucao, monta e ativa plano, ve historico
- [ ] 7.2 Prints 360/1280, Gate 2, CI verde, merge, arquivar change

## 8. Follow-ups (fora)

- [ ] 8.1 Orcamento/aprovacao/pendentes (RF-ODO-06..08) com E5.6
- [ ] 8.2 Tela de gestao do catalogo
- [ ] 8.3 Legenda validada por dentista parceiro (junto de P-05)
