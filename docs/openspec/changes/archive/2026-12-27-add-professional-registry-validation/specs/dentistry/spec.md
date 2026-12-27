## ADDED Requirements

### Requirement: Escrita odontologica exige registro profissional ativo

Rota de escrita de odontograma (rascunho, lancamentos, anulacao) e plano de tratamento SHALL exigir registro `active` (RN-22). Sem isso MUST responder 403 `professional_registry_inactive` auditado. Leitura MUST seguir liberada.

#### Scenario: Registro pendente lanca no odontograma

- **GIVEN** clinico com registro `pending`
- **WHEN** `POST /api/dentistry/patients/{P}/odontogram/entries`
- **THEN** 403 `professional_registry_inactive` auditado
