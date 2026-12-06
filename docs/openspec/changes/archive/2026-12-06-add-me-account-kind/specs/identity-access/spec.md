## MODIFIED Requirements

### Requirement: Contexto do usuario

`GET /api/me/context` SHALL devolver usuario (id, nome, e-mail), tipo de conta (`accountKind`), org ativa, unidade ativa, unidades com vinculo na org, papeis na unidade ativa e permissoes efetivas (uniao dos papeis). `accountKind` SHALL ser `platform` para super admin, senao `team` se ha vinculo proprio em qualquer org, senao `patient`; vale com e sem org ativa. Paciente e super admin SHALL receber contexto sem permissao de equipe.

#### Scenario: Admin

- **GIVEN** admin da U1
- **WHEN** pede contexto
- **THEN** `accountKind` = `team`; permissoes incluem `units.manage`; nenhuma permissao clinica

#### Scenario: Paciente

- **GIVEN** paciente logado
- **WHEN** pede contexto
- **THEN** 200, `accountKind` = `patient`, sem org ativa, lista de permissoes vazia

#### Scenario: Equipe sem org escolhida

- **GIVEN** usuario com vinculo em 2 orgs, token sem `tid`
- **WHEN** pede contexto
- **THEN** `accountKind` = `team`, sem org ativa, permissoes vazias

#### Scenario: Super admin com vinculo

- **GIVEN** super admin que tambem tem vinculo de equipe
- **WHEN** pede contexto
- **THEN** `accountKind` = `platform`

#### Scenario: Isolamento A x B

- **GIVEN** usuario com vinculo so na org B
- **WHEN** pede contexto com token da org B
- **THEN** `accountKind` = `team`; nenhuma unidade da org A no contexto
