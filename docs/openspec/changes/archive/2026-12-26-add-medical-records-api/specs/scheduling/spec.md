## MODIFIED Requirements

### Requirement: Diretorio de consultas

`Scheduling.Contracts` SHALL expor `IAppointmentDirectory` com id, unidade, paciente, servico, status e inicio da consulta, respeitando o tenant atual. Consulta de outro tenant MUST retornar ausente. Diretorio SHALL expor tambem se paciente tem ou teve consulta nao cancelada em conjunto de unidades e `IsLiveAppointmentOfPatientAsync` (consulta do paciente, da unidade, nao cancelada), para evolucao so ligar consulta valida.

#### Scenario: Consulta de outro tenant

- **GIVEN** consulta C no tenant A
- **WHEN** modulo do tenant B busca C no diretorio
- **THEN** resultado ausente

#### Scenario: Consulta so cancelada

- **GIVEN** paciente com unica consulta cancelada em U
- **WHEN** diretorio pergunta por U
- **THEN** resposta falso

#### Scenario: Consulta viva de outro paciente

- **GIVEN** consulta viva do paciente P1 na unidade U
- **WHEN** diretorio pergunta se consulta e viva de P2 em U
- **THEN** resposta falso
