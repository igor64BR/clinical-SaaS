# dentistry Specification

## Purpose

Modulo Odontologia (especialidade plugavel): odontograma append-only por dente/face, catalogo de procedimentos, plano de tratamento versionado (rascunho, ativo, substituido). So papel clinico da unidade le e grava. Todo acesso e todo 403 auditados.

## Requirements

### Requirement: Isolamento dos dados odontologicos

Toda tabela do schema `dentistry` SHALL ter `tenant_id` e RLS ENABLE + FORCE com policy `tenant_isolation`.

#### Scenario: Odontograma de outra organizacao

- **GIVEN** paciente P com odontograma no tenant A
- **WHEN** clinico do tenant B pede `GET /api/dentistry/patients/{P}/odontogram`
- **THEN** resposta 404

#### Scenario: Plano de outra organizacao

- **GIVEN** plano de tratamento do paciente P no tenant A
- **WHEN** clinico do tenant B pede `GET /api/dentistry/patients/{P}/treatment-plans`
- **THEN** resposta 404

#### Scenario: Catalogo de outra organizacao

- **GIVEN** procedimento X no catalogo do tenant A
- **WHEN** admin do tenant B pede `PUT /api/dentistry/procedures/{X}`
- **THEN** resposta 404

### Requirement: Escopo clinico igual ao prontuario

Leitura e escrita odontologica SHALL exigir o mesmo escopo do prontuario (RN-23): papel clinico na unidade ativa e consulta nao cancelada do paciente nessa unidade. Fora disso MUST responder 403 e gravar em `audit.access_denied_events` e `audit.clinical_access_events` (acao `denied`, recurso `odontogram` ou `treatment-plan`, paciente opaco), sem conteudo clinico.

#### Scenario: Secretario tenta ler odontograma

- **GIVEN** secretario da unidade U
- **WHEN** pede `GET /api/dentistry/patients/{P}/odontogram`
- **THEN** resposta 403 e evento negado gravado

#### Scenario: Admin tenta ler plano

- **GIVEN** admin da unidade U
- **WHEN** pede `GET /api/dentistry/patients/{P}/treatment-plans`
- **THEN** resposta 403 auditada

#### Scenario: Clinico sem consulta do paciente na unidade

- **GIVEN** clinico de U2 e paciente P com consultas so em U1
- **WHEN** pede o odontograma de P
- **THEN** resposta 403 com evento `denied` recurso `odontogram`

#### Scenario: Super admin e paciente

- **GIVEN** super admin ou o proprio paciente
- **WHEN** chama qualquer rota clinica de `/api/dentistry/patients`
- **THEN** resposta 403 auditada

### Requirement: Auditoria de acesso odontologico

Toda leitura e escrita clinica odontologica SHALL gravar evento em `audit.clinical_access_events` com usuario, data/hora, unidade, paciente opaco, recurso e acao.

#### Scenario: Leitura do odontograma auditada

- **GIVEN** clinico em escopo
- **WHEN** le o odontograma
- **THEN** evento `read` recurso `odontogram` gravado

#### Scenario: Ativacao de plano auditada

- **GIVEN** clinico autor de rascunho
- **WHEN** ativa o plano
- **THEN** evento `write` recurso `treatment-plan` gravado

### Requirement: Odontograma FDI

Odontograma SHALL (RF-ODO-02) aceitar denticao permanente (11-48) e decidua (51-85). Marcacao SHALL ser por dente inteiro ou faces M, D, O, V, L (O/I e L/P so rotulo). Tipo SHALL ser condicao da legenda fixa ou procedimento do catalogo da unidade. Dente ou face invalida MUST responder 400.

#### Scenario: Carie em face oclusal

- **GIVEN** clinico em escopo e evolucao E sua do paciente
- **WHEN** envia lancamento dente 36, faces [O], condicao `caries`, evolucao E
- **THEN** resposta 201 e odontograma mostra carie em 36-O

#### Scenario: Dente inexistente

- **GIVEN** clinico em escopo
- **WHEN** envia lancamento dente 19
- **THEN** resposta 400 com erro no campo `tooth`

#### Scenario: Ausente com face

- **GIVEN** clinico em escopo
- **WHEN** envia condicao `missing` com faces [M]
- **THEN** resposta 400

#### Scenario: Denticao decidua

- **GIVEN** lancamento no dente 55
- **WHEN** clinico pede odontograma `dentition=deciduous`
- **THEN** 55 aparece com a marcacao

### Requirement: Lancamento ligado a evolucao

Lancamento SHALL exigir `evolutionId` de evolucao do mesmo paciente e do mesmo autor. Lote SHALL ser transacional: um item invalido rejeita o lote todo.

#### Scenario: Evolucao de outro clinico

- **GIVEN** evolucao E do clinico X
- **WHEN** clinico Y envia lancamento com E
- **THEN** resposta 400 e nada gravado

#### Scenario: Lote com item invalido

- **GIVEN** lote com 2 itens validos e 1 dente invalido
- **WHEN** clinico envia
- **THEN** resposta 400 e nenhum item gravado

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

### Requirement: Catalogo de procedimentos por unidade

Unidade odonto SHALL ter catalogo com codigo unico na unidade, nome, preco padrao e servico agendavel opcional. Catalogo padrao SHALL ser semeado. Admin SHALL criar, editar e desativar; nunca apagar. Clinico SHALL ler.

#### Scenario: Codigo duplicado

- **GIVEN** procedimento `REST-1F` na unidade U
- **WHEN** admin cria outro `REST-1F` em U
- **THEN** resposta 409

#### Scenario: Clinico tenta editar catalogo

- **GIVEN** clinico da unidade U
- **WHEN** pede `PUT /api/dentistry/procedures/{id}`
- **THEN** resposta 403 auditada

#### Scenario: Procedimento desativado

- **GIVEN** procedimento desativado
- **WHEN** clinico lista catalogo sem `includeInactive`
- **THEN** procedimento nao aparece e itens de plano antigos continuam legiveis

### Requirement: Plano de tratamento versionado

Plano SHALL ter itens com procedimento, dente/faces opcionais, quantidade, valor unitario, etapa e ordem, e total calculado. So o autor SHALL alterar o rascunho. Ativar SHALL congelar a versao e marcar a anterior `superseded`. Outro clinico SHALL criar nova versao a partir da atual. Versoes anteriores MUST continuar legiveis.

#### Scenario: Autor monta e ativa

- **GIVEN** clinico X em escopo
- **WHEN** cria rascunho, envia 3 itens em 2 etapas e ativa
- **THEN** versao 1 `active` com total = soma de quantidade x valor

#### Scenario: Outro clinico altera rascunho alheio

- **GIVEN** rascunho do clinico X
- **WHEN** clinico Y envia itens nesse rascunho
- **THEN** resposta 403

#### Scenario: Nova versao por outro clinico

- **GIVEN** versao 1 ativa do clinico X
- **WHEN** clinico Y cria plano `basedOn` versao 1 e ativa
- **THEN** versao 2 `active` com itens copiados e versao 1 `superseded` legivel

#### Scenario: Segundo rascunho

- **GIVEN** rascunho aberto do paciente
- **WHEN** clinico cria outro rascunho
- **THEN** resposta 409

#### Scenario: Versao desatualizada

- **GIVEN** rascunho alterado por outra aba
- **WHEN** autor envia itens com `If-Match` antigo
- **THEN** resposta 409

### Requirement: Realizado baixa item do plano

Lancamento `procedure/done` com `planItemId` do plano ativo SHALL marcar o item `done` na mesma transacao. Odontograma SHALL projetar itens pendentes do plano ativo como `planned`.

#### Scenario: Procedimento realizado

- **GIVEN** item pendente restauracao 36-O no plano ativo
- **WHEN** clinico lanca `procedure/done` com esse `planItemId`
- **THEN** item fica `done` e 36-O mostra realizado

#### Scenario: Planejado no odontograma

- **GIVEN** plano ativo com item pendente no dente 46
- **WHEN** clinico le o odontograma
- **THEN** 46 mostra procedimento `planned`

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

### Requirement: Escrita odontologica exige registro profissional ativo

Rota de escrita de odontograma (rascunho, lancamentos, anulacao) e plano de tratamento SHALL exigir registro `active` (RN-22). Sem isso MUST responder 403 `professional_registry_inactive` auditado. Leitura MUST seguir liberada.

#### Scenario: Registro pendente lanca no odontograma

- **GIVEN** clinico com registro `pending`
- **WHEN** `POST /api/dentistry/patients/{P}/odontogram/entries`
- **THEN** 403 `professional_registry_inactive` auditado
