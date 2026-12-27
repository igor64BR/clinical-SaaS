## ADDED Requirements

### Requirement: Escrita exige registro profissional ativo

Rota de escrita do prontuario (anamnese, evolucao, adendo) SHALL exigir registro profissional `active` do autor (RN-22). Sem isso MUST responder 403 com `code = professional_registry_inactive` e gravar 1 linha em `audit.access_denied_events` com esse motivo. Leitura MUST seguir liberada.

#### Scenario: Registro inativo escreve

- **GIVEN** clinico com registro `inactive`
- **WHEN** `POST /api/medical-records/{P}/evolutions`
- **THEN** 403 `professional_registry_inactive` auditado

#### Scenario: Registro inativo le o proprio historico

- **GIVEN** clinico com registro `inactive`
- **WHEN** `GET /api/medical-records/{P}`
- **THEN** resposta 200
