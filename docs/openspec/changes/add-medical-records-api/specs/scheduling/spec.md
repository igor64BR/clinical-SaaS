## MODIFIED Requirements

### Requirement: Diretorio de consultas

`Scheduling.Contracts` SHALL expor consulta se paciente tem ou teve consulta nao cancelada em conjunto de unidades, no tenant pedido.

#### Scenario: Consulta so cancelada

- **GIVEN** paciente com unica consulta cancelada em U
- **WHEN** diretorio pergunta por U
- **THEN** resposta falso

#### Scenario: Consulta viva de outro paciente

- **GIVEN** consulta viva do paciente P1 na unidade U
- **WHEN** diretorio pergunta se consulta e viva de P2 em U
- **THEN** resposta falso

Diretorio SHALL expor tambem `IsLiveAppointmentOfPatientAsync` (consulta existe no tenant, e do paciente, da unidade, nao cancelada): evolucao so liga consulta valida.
