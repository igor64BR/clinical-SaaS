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

### Requirement: Isolamento do prontuario

Toda tabela do schema `medical_records` SHALL ter `tenant_id` e RLS ENABLE + FORCE.

#### Scenario: Prontuario de outra organizacao

- **GIVEN** prontuario do paciente P no tenant A
- **WHEN** clinico do tenant B pede `GET /api/medical-records/{P}`
- **THEN** resposta 404

### Requirement: Escopo de leitura clinica

Leitura SHALL exigir papel clinico na unidade ativa e consulta nao cancelada do paciente em unidade onde o clinico atua. Fora disso MUST responder 403 e gravar tentativa em `audit.access_denied_events` sem conteudo clinico.

#### Scenario: Secretario tenta ler

- **GIVEN** secretario da unidade U
- **WHEN** pede `GET /api/medical-records/{P}`
- **THEN** resposta 403 auditada

#### Scenario: Clinico sem consulta com o paciente na sua unidade

- **GIVEN** clinico de U2 e paciente com consultas so em U1
- **WHEN** clinico pede o prontuario
- **THEN** resposta 403 auditada

### Requirement: Anamnese versionada

Anamnese SHALL seguir template da especialidade. Atualizacao SHALL criar nova versao; anteriores MUST continuar legiveis.

#### Scenario: Segunda versao

- **GIVEN** anamnese v1
- **WHEN** clinico envia nova anamnese
- **THEN** v2 atual e v1 listada em versoes

### Requirement: Evolucao append-only

Evolucao MUST NOT ser alterada nem apagada. Correcao SHALL ser adendo do autor com motivo.

#### Scenario: Adendo de outro clinico

- **GIVEN** evolucao do clinico X
- **WHEN** clinico Y envia adendo
- **THEN** resposta 403

#### Scenario: UPDATE direto no banco

- **GIVEN** role `clinical_app`
- **WHEN** executa UPDATE em evolucao
- **THEN** banco nega

### Requirement: Auditoria de acesso clinico

Toda leitura e escrita no prontuario SHALL gravar evento com usuario, data/hora, unidade, paciente opaco, recurso e acao.

#### Scenario: Leitura auditada

- **GIVEN** clinico em escopo
- **WHEN** le o prontuario
- **THEN** evento de leitura gravado

### Requirement: Alertas clinicos

Resposta do prontuario SHALL trazer no topo alertas derivados da anamnese atual.

#### Scenario: Alergia informada

- **GIVEN** anamnese atual com alergia a penicilina
- **WHEN** clinico le o prontuario
- **THEN** alerta de alergia no topo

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
