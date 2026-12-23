## ADDED Requirements

### Requirement: Destinos da agenda construidos

Destinos Agenda e Minha agenda SHALL aparecer como construidos para quem tem `scheduling.read`; Minha agenda so para clinico.

#### Scenario: Clinico ve Minha agenda

- **GIVEN** clinico com `scheduling.read`
- **WHEN** abre o shell
- **THEN** menu mostra Agenda e Minha agenda
