## ADDED Requirements

### Requirement: Permissoes de agenda

Catalogo SHALL ganhar `scheduling.read`, `scheduling.write`, `scheduling.write-unit` e `scheduling.manage-hours`. Secretario SHALL ter read, write e write-unit. Clinico SHALL ter read e write. Admin SHALL ter as quatro. Paciente e super admin MUST NOT receber nenhuma.

#### Scenario: Paciente sem acesso a agenda da equipe

- **GIVEN** usuario paciente autenticado
- **WHEN** pede `GET /api/scheduling/appointments`
- **THEN** resposta 403 auditada

#### Scenario: Papeis da equipe

- **GIVEN** secretario, clinico e admin da mesma unidade
- **WHEN** cada um pede o proprio contexto
- **THEN** permissoes de agenda batem com a regra acima

### Requirement: Diretorio de papeis

`Identity.Contracts` SHALL expor `IMembershipDirectory` para outros modulos checarem se usuario tem papel clinico em unidade. Consulta MUST rodar no tenant pedido.

#### Scenario: Usuario de outra organizacao

- **GIVEN** clinico da org B
- **WHEN** agenda da org A pergunta se ele e clinico da unidade X da org A
- **THEN** resposta falso
