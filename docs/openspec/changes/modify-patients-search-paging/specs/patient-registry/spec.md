## MODIFIED Requirements

### Requirement: Busca em um campo

`GET /patients?q=` SHALL buscar CPF e celular por igualdade no blind index e nome por similaridade sem acento (RF-PAC-08). `q` vazio ou ausente SHALL listar pacientes da org, mais recentes primeiro (atualizado ou criado). Resultado SHALL ser paginado por cursor keyset: `pageSize` padrao 20, maximo 50; resposta traz `nextCursor`, nulo no fim.

#### Scenario: Busca por nome sem acento

- **GIVEN** paciente "Joao Conceicao" grafado com acento
- **WHEN** clinico busca `q=joao concei`
- **THEN** paciente aparece no resultado

#### Scenario: Lista sem termo mostra recentes

- **GIVEN** paciente A criado antes de B, depois A atualizado
- **WHEN** secretario lista sem `q`
- **THEN** A vem antes de B

#### Scenario: Lazy load por cursor

- **GIVEN** 23 pacientes na org
- **WHEN** lista com `pageSize` padrao e segue `nextCursor`
- **THEN** recebe 20, depois 3 sem repetir, e `nextCursor` nulo

#### Scenario: pageSize fora do limite

- **WHEN** pede `pageSize=51` ou cursor invalido
- **THEN** responde 400

#### Scenario: Lista sem termo isolada por org

- **GIVEN** paciente na org B
- **WHEN** usuario da org A lista sem `q`
- **THEN** paciente de B nao aparece
