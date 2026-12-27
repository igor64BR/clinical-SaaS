## ADDED Requirements

### Requirement: Opcoes de autoagendamento do paciente

Paciente ligado SHALL listar em `GET /api/scheduling/me/options` unidades ativas da organizacao, com servicos agendaveis e clinicos habilitados (id e nome so). Papel paciente nao tem permissao de catalogo, unidade nem agenda: sem essa rota, tela nao descobre o que marcar. Rota MUST exigir `scheduling.self`, MUST NOT listar outra organizacao e MUST omitir unidade ou servico sem clinico habilitado. Lista de `/me/appointments` SHALL trazer `clinicianName`.

#### Scenario: Paciente lista opcoes

- **GIVEN** paciente ligado, unidade com servico e clinico habilitado
- **WHEN** chama `GET /api/scheduling/me/options`
- **THEN** recebe so unidades da propria organizacao, com servicos e clinicos

#### Scenario: Equipe chama rota do paciente

- **GIVEN** secretario
- **WHEN** chama a rota
- **THEN** 403
