## ADDED Requirements

### Requirement: Diretorio de consultas

`Scheduling.Contracts` SHALL expor consulta se paciente tem ou teve consulta nao cancelada em conjunto de unidades, no tenant pedido.

#### Scenario: Consulta so cancelada

- **GIVEN** paciente com unica consulta cancelada em U
- **WHEN** diretorio pergunta por U
- **THEN** resposta falso
