## ADDED Requirements

### Requirement: Permissoes odontologicas

Catalogo SHALL ganhar `dentistry.read` e `dentistry.write` so para clinico, e `dentistry.catalog.manage` so para admin da unidade. Secretario, super admin e paciente MUST NOT receber nenhuma `dentistry.*`. Admin MUST NOT receber `dentistry.read` nem `dentistry.write`.

#### Scenario: Admin sem acesso clinico odonto

- **GIVEN** admin da unidade
- **WHEN** pede o proprio contexto
- **THEN** tem `dentistry.catalog.manage` e nenhuma `dentistry.read`/`dentistry.write`

#### Scenario: Multipapel

- **GIVEN** usuario clinico em U1 e admin em U2
- **WHEN** ativa U2
- **THEN** contexto tem `dentistry.catalog.manage` e nao tem `dentistry.read`
