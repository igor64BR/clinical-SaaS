## MODIFIED Requirements

### Requirement: Sem sobreposicao

Duas consultas ativas do mesmo clinico MUST NOT se sobrepor. Banco SHALL garantir (constraint de exclusao), tambem sob concorrencia. Gravacoes concorrentes do mesmo clinico SHALL ser serializadas, e corrida MUST NOT responder 500.

#### Scenario: Conflito de horario

- **GIVEN** consulta ativa do clinico X 09:00-09:30
- **WHEN** equipe cria outra para X 09:15-09:45
- **THEN** resposta 409

#### Scenario: Corrida pelo mesmo horario

- **GIVEN** dois pedidos simultaneos para o mesmo clinico e horario
- **WHEN** ambos chegam
- **THEN** um 201 e outro 409

#### Scenario: Muitos pedidos sobrepostos simultaneos

- **GIVEN** varios pedidos simultaneos e sobrepostos para o mesmo clinico
- **WHEN** todos chegam
- **THEN** cada resposta e 201 ou 409, nenhuma 500, e o banco nao tem sobreposicao

#### Scenario: Cancelada libera horario

- **GIVEN** consulta cancelada do clinico X 09:00-09:30
- **WHEN** equipe cria outra para X 09:00-09:30
- **THEN** resposta 201

#### Scenario: Transicao invalida

- **GIVEN** consulta cancelada
- **WHEN** equipe marca realizada
- **THEN** resposta 409
