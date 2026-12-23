# medical-records Specification

## Purpose

Prontuario clinico por paciente: evolucao append-only, adendo do autor, anamnese versionada. So papel clinico da unidade le. Todo 403 auditado.

## Requirements

### Requirement: Acesso negado auditado com contexto

Todo 403 em rota `/api/medical-records` SHALL gravar uma linha em `audit.access_denied_events` com usuario, tenant, unidade, recurso, paciente alvo opaco, acao, data/hora do servidor, IP de origem e user agent. MUST valer para negacao por permissao e por escopo RN-23. Linha MUST NOT ter conteudo clinico.

#### Scenario: Secretario abre prontuario

- **GIVEN** secretario da unidade U e paciente P
- **WHEN** pede `GET /api/medical-records/{P}` de IP 203.0.113.7
- **THEN** resposta 403 sem corpo clinico
- **AND** uma linha com usuario, tenant, U, recurso `medical-record`, paciente P, acao `read`, IP 203.0.113.7

#### Scenario: Clinico fora de escopo escreve evolucao

- **GIVEN** clinico de U2 sem consulta de P em U2
- **WHEN** envia `POST /api/medical-records/{P}/evolutions`
- **THEN** resposta 403 e linha com acao `write` e paciente P

#### Scenario: Atras de proxy confiavel

- **GIVEN** requisicao com `X-Forwarded-For: 198.51.100.9` vinda de proxy configurado
- **WHEN** 403 ocorre
- **THEN** IP gravado e 198.51.100.9

### Requirement: Trilha de auditoria imutavel

Role `clinical_app` SHALL ter so SELECT e INSERT em `audit.access_denied_events` e `audit.clinical_access_events`. API MUST NOT expor rota que altere ou apague auditoria.

#### Scenario: UPDATE na auditoria

- **GIVEN** role `clinical_app`
- **WHEN** executa UPDATE ou DELETE em `audit.access_denied_events`
- **THEN** banco nega

### Requirement: Autor identificado

Evolucao e adendo SHALL retornar `authorName` alem de `authorUserId` (RNF-REG-01).

#### Scenario: Lista com autor

- **GIVEN** evolucao do clinico Ana
- **WHEN** clinico em escopo lista evolucoes
- **THEN** item traz `authorName` Ana

### Requirement: Rotas de evolucao

API SHALL expor `GET /api/medical-records/{patientId}/evolutions?page&pageSize` (mais nova primeiro, pageSize max 50) e `GET /api/medical-records/{patientId}/evolutions/{evolutionId}` com adendos. Leitura MUST ser auditada e isolada por tenant.

#### Scenario: Evolucao de outro tenant

- **GIVEN** evolucao E no tenant A
- **WHEN** clinico do tenant B pede E
- **THEN** resposta 404

#### Scenario: Evolucao de outro paciente

- **GIVEN** evolucao E do paciente P1
- **WHEN** clinico pede `GET .../{P2}/evolutions/{E}`
- **THEN** resposta 404
