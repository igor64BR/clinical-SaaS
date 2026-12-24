## ADDED Requirements

### Requirement: Grupo de unidade so para equipe

Hub SHALL adicionar conexao em `unit:{tid}:{uid}` so se conta for equipe na unidade. Paciente SHALL entrar so em `account:{sub}`.

#### Scenario: Paciente

- **GIVEN** paciente conectado com tenant da clinica
- **WHEN** consulta da unidade muda
- **THEN** paciente nao recebe `agendaChanged`
