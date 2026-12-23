## 1. Dados

- [ ] 1.1 DbContext + schema `dentistry`; entidades marca, catalogo, procedimento, plano, item; RLS ENABLE+FORCE; GRANT SELECT/INSERT nas append-only
- [ ] 1.2 Migration + bundle + passo `migrate`

## 2. Dominio e contratos

- [ ] 2.1 FDI, denticoes, faces por tipo de dente, legenda de condicoes
- [ ] 2.2 `IEvolutionExtension` odonto (marcas na evolucao, mesma transacao)
- [ ] 2.3 Reuso da politica de escopo RN-23 via Contracts
- [ ] 2.4 Permissoes `dentistry.*` no RolePermissionMap

## 3. API (TDD)

- [ ] 3.1 Catalogo CRUD + catalogo padrao por unidade odonto
- [ ] 3.2 Odontograma: leitura atual, `asOf`, historico por dente
- [ ] 3.3 Marcacoes e procedimentos ligados a evolucao
- [ ] 3.4 Plano de tratamento versionado
- [ ] 3.5 Auditoria de acesso e 403 auditado em toda rota

## 4. Testes

- [ ] 4.1 Isolamento A x B em todo endpoint
- [ ] 4.2 Matriz de papeis e clinico fora de escopo
- [ ] 4.3 Append-only: UPDATE/DELETE negado no banco
- [ ] 4.4 Validacao FDI/face, `asOf`, snapshot de preco
- [ ] 4.5 Arquitetura: nucleo nao referencia Dentistry

## 5. Fechamento

- [ ] 5.1 Seed, OpenAPI, cliente TS, CI verde

## 6. Follow-ups (fora desta change)

- [ ] 6.1 P-05: anamnese e catalogo padrao definitivos
- [ ] 6.2 RN-22: validar CRO
- [ ] 6.3 Orcamento/aprovacao/pendentes com Pagamentos
