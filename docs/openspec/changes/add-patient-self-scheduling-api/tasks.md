# Tarefas

## 1. Politica da unidade

- [ ] 1.1 Teste: GET padrao, PUT admin, PUT sem `units.manage` 403, isolamento tenant A x B
- [ ] 1.2 Entidade, migration com RLS ENABLE + FORCE, rotas

## 2. Autoagendamento

- [ ] 2.1 Permissao `scheduling.self` no papel paciente; `PolicyCoverageTests` verde
- [ ] 2.2 Teste: status inicial segue politica; sem cadastro ligado 404; horario ocupado 409; isolamento A x B
- [ ] 2.3 Rotas de disponibilidade, lista e criacao do paciente

## 3. Cancelar e remarcar pelo paciente

- [ ] 3.1 Teste: dentro da antecedencia ok; fora 422 `self-service-notice`; consulta de outro paciente 404; remarcar mantem id e cobranca
- [ ] 3.2 Rotas

## 4. Fechamento

- [ ] 4.1 OpenAPI + cliente TS regenerados
- [ ] 4.2 `dotnet format`, testes, `openspec validate --all --strict`
