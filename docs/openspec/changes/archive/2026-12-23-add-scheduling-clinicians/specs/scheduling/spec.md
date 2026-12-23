## ADDED Requirements

### Requirement: Clinicos da unidade para agenda

Sistema SHALL listar clinicos da unidade ativa em `GET /api/scheduling/clinicians?unitId=`, so id e nome, ordem por nome, com permissao `scheduling.read`. Unidade fora do token ou de outra org SHALL responder 404. Resposta MUST NOT trazer dado clinico.

#### Scenario: Secretaria lista clinicos

- **WHEN** secretaria pede clinicos da propria unidade
- **THEN** recebe clinicos da unidade, sem secretaria nem admin

#### Scenario: Unidade de outra org

- **WHEN** usuario da org A pede clinicos da unidade da org B
- **THEN** recebe 404 e nada da org B
