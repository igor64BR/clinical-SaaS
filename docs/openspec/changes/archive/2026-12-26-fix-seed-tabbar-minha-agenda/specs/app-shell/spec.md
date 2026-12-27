## ADDED Requirements

### Requirement: Tab ativa segue a origem da consulta

Consulta aberta pela Minha agenda SHALL manter a tab Minha agenda ativa e voltar para ela.

#### Scenario: Clinico abre consulta pela Minha agenda

- **GIVEN** clinico na Minha agenda
- **WHEN** toca numa consulta
- **THEN** URL fica em /app/minha-agenda/:id, tab Minha agenda ativa e voltar leva a Minha agenda
