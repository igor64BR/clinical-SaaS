## ADDED Requirements

### Requirement: Destino prontuario por contexto

Shell SHALL expor prontuario so como acao dentro de paciente e consulta, nunca como item de menu global, e so para contexto com `medical-records.read`.

#### Scenario: Clinico na consulta

- **GIVEN** clinico no detalhe da consulta
- **WHEN** tela carrega
- **THEN** acao Abrir prontuario leva ao prontuario do paciente com a consulta pre-selecionada para nova evolucao
