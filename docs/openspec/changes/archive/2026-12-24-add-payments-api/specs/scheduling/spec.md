## ADDED Requirements

### Requirement: Diretorio de consultas

`Scheduling.Contracts` SHALL expor `IAppointmentDirectory` com id, unidade, paciente, servico, status e inicio da consulta, respeitando o tenant atual. Consulta de outro tenant MUST retornar ausente.

#### Scenario: Consulta de outro tenant

- **GIVEN** consulta C no tenant A
- **WHEN** modulo do tenant B busca C no diretorio
- **THEN** resultado ausente
