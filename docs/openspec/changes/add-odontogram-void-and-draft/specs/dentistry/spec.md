## MODIFIED Requirements

### Requirement: Historico append-only

Lancamento MUST NOT ser alterado nem apagado. Correcao SHALL ser anulacao pelo autor com motivo de 5 a 300 caracteres apos trim. Estado em data passada SHALL ser consultavel. Historico por dente SHALL listar lancamentos e anulacoes em ordem com autor e data.

#### Scenario: Estado em data passada

- **GIVEN** carie em 36-O em 01/03 e restauracao em 36-O em 10/03
- **WHEN** clinico pede odontograma `at=2026-03-05`
- **THEN** 36-O mostra carie, sem restauracao

#### Scenario: Anulacao pelo autor

- **GIVEN** lancamento L do clinico X
- **WHEN** X anula L com motivo
- **THEN** L some do estado atual e continua no historico do dente marcado como anulado

#### Scenario: Motivo curto

- **GIVEN** lancamento L do clinico X
- **WHEN** X anula L com motivo "erro"
- **THEN** resposta 400 com erro no campo `reason`

#### Scenario: Anulacao por outro clinico

- **GIVEN** lancamento L do clinico X
- **WHEN** clinico Y anula L
- **THEN** resposta 403

#### Scenario: UPDATE direto no banco

- **GIVEN** role `clinical_app`
- **WHEN** executa UPDATE ou DELETE em `dentistry.odontogram_entries`
- **THEN** banco nega

## ADDED Requirements

### Requirement: Rascunho de lote no servidor

Back SHALL guardar um rascunho de marcacoes por tenant, paciente e autor em `dentistry.odontogram_drafts`, com RLS ENABLE e FORCE. Acesso SHALL exigir `dentistry.write` e escopo RN-23, e SHALL ser auditado. Rascunho SHALL expirar 7 dias apos a ultima gravacao. Gravacao SHALL usar `If-Match` com versao; versao divergente MUST responder 412. Lote gravado com sucesso SHALL apagar o rascunho do autor na mesma transacao.

#### Scenario: Restaurar em outro aparelho

- **GIVEN** clinico X gravou rascunho com 2 marcas do paciente P
- **WHEN** X pede o rascunho de P em outro aparelho
- **THEN** recebe as 2 marcas e a versao

#### Scenario: Rascunho de outro autor

- **GIVEN** rascunho do clinico X para P
- **WHEN** clinico Y pede o rascunho de P
- **THEN** resposta 404 sem conteudo de X

#### Scenario: Isolamento entre tenants

- **GIVEN** rascunho no tenant A
- **WHEN** usuario do tenant B consulta com o mesmo paciente
- **THEN** nada e retornado

#### Scenario: Versao divergente

- **GIVEN** rascunho na versao 3
- **WHEN** PUT com `If-Match: 2`
- **THEN** resposta 412 com versao atual

#### Scenario: Expirado

- **GIVEN** rascunho gravado ha 8 dias
- **WHEN** autor pede o rascunho
- **THEN** resposta 404 e rascunho apagado

#### Scenario: Lote salvo limpa rascunho

- **GIVEN** rascunho do autor X para P
- **WHEN** X grava lote de P com sucesso
- **THEN** rascunho de X para P nao existe mais
