# Tarefas

## 1. Politica da unidade

- [x] 1.1 Teste: GET padrao, PUT admin, PUT sem `units.manage` 403, isolamento tenant A x B
- [x] 1.2 Entidade, migration com RLS ENABLE + FORCE, rotas

## 2. Autoagendamento

- [x] 2.1 Permissao `scheduling.self` no papel paciente; `PolicyCoverageTests` verde
- [x] 2.2 Teste: status inicial segue politica; sem cadastro ligado 404; horario ocupado 409; isolamento A x B
- [x] 2.3 Rotas de disponibilidade, lista e criacao do paciente

## 3. Cancelar e remarcar pelo paciente

- [x] 3.1 Teste: dentro da antecedencia ok; fora 422 `self-service-notice`; consulta de outro paciente 404; remarcar mantem id e cobranca
- [x] 3.2 Rotas

## 4. Fechamento

- [x] 4.1 OpenAPI + cliente TS regenerados
- [x] 4.2 `dotnet format`, testes, `openspec validate --all --strict`
