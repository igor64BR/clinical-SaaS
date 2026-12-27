## ADDED Requirements

### Requirement: Registro profissional do clinico

Admin da unidade SHALL registrar CRO e UF do clinico, validar e inativar o registro (RF-IAM-14). Registro novo ou com numero/UF mudado MUST ficar `pending`. Tabela com `tenant_id` e RLS ENABLE + FORCE.

#### Scenario: Validar registro

- **GIVEN** clinico com registro `pending`
- **WHEN** admin valida
- **THEN** status `active` com quem e quando

#### Scenario: Editar volta a pendente

- **GIVEN** registro `active`
- **WHEN** admin muda o numero
- **THEN** status `pending`

#### Scenario: Outra organizacao

- **GIVEN** clinico do tenant A
- **WHEN** admin do tenant B tenta validar
- **THEN** resposta 404

### Requirement: Permissao de registro profissional

Catalogo SHALL ganhar `professional-registries.manage`, so admin da unidade. Secretario, clinico, super admin e paciente MUST NOT receber.

#### Scenario: Clinico tenta validar o proprio registro

- **GIVEN** clinico da unidade
- **WHEN** chama `POST /api/professional-registries/{userId}/validate`
- **THEN** resposta 403 auditada
