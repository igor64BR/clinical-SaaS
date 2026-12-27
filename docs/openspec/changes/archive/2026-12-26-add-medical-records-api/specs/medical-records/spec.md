## ADDED Requirements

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
