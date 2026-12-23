## ADDED Requirements

### Requirement: Isolamento do modulo odonto

Toda tabela do schema `dentistry` SHALL ter `tenant_id` e RLS ENABLE + FORCE.

#### Scenario: Odontograma de outra organizacao

- **GIVEN** odontograma do paciente P no tenant A
- **WHEN** clinico do tenant B pede `GET /api/dentistry/patients/{P}/odontogram`
- **THEN** resposta 404

### Requirement: Escopo clinico do odontograma

Leitura e escrita SHALL seguir RN-23: clinico ativo na unidade ativa e paciente com consulta nao cancelada em unidade onde o clinico atua. Fora disso MUST responder 403 e gravar em `audit.access_denied_events` sem conteudo clinico.

#### Scenario: Admin tenta ler

- **GIVEN** admin da unidade
- **WHEN** pede o odontograma
- **THEN** 403 auditado

#### Scenario: Clinico sem consulta na sua unidade

- **GIVEN** clinico de U2, paciente com consultas so em U1
- **WHEN** pede o odontograma
- **THEN** 403 auditado

### Requirement: Notacao FDI e faces

Marcacao SHALL usar dente FDI valido (11-48 permanente, 51-85 decidua) e face valida para o tipo de dente (M, D, O/I, V, L/P). Dente ou face invalido MUST responder 422.

#### Scenario: Dente inexistente

- **GIVEN** clinico em escopo
- **WHEN** marca dente 19
- **THEN** 422

#### Scenario: Face invalida

- **GIVEN** clinico em escopo
- **WHEN** marca face O em incisivo 11
- **THEN** 422

### Requirement: Odontograma append-only com historico

Marcacao MUST NOT ser alterada nem apagada. Cada marcacao SHALL guardar dente, face, condicao, status, autor, unidade, data servidor e evolucao. Estado atual SHALL ser a ultima marcacao por dente/face; `asOf` SHALL devolver o estado na data.

#### Scenario: Estado em data passada

- **GIVEN** carie no 16 em D1 e restauracao no 16 em D2
- **WHEN** clinico pede `asOf` entre D1 e D2
- **THEN** 16 com carie

#### Scenario: UPDATE direto no banco

- **GIVEN** role `clinical_app`
- **WHEN** executa UPDATE ou DELETE em `odontogram_marks`
- **THEN** banco nega

### Requirement: Marcacao ligada a evolucao

Toda marcacao e todo procedimento SHALL apontar evolucao do autor no mesmo paciente. Sem evolucao MUST responder 422. Evolucao e marcacoes SHALL gravar na mesma transacao.

#### Scenario: Marcacao sem evolucao

- **GIVEN** clinico em escopo
- **WHEN** envia marcacao sem `evolutionId` nem evolucao nova
- **THEN** 422

#### Scenario: Evolucao de outro clinico

- **GIVEN** evolucao do clinico X
- **WHEN** clinico Y liga marcacao a ela
- **THEN** 403

### Requirement: Procedimento por dente e face

Procedimento SHALL referenciar item do catalogo da unidade, dente/face, quantidade e status planejado ou realizado. Realizado SHALL gravar preco do catalogo no momento.

#### Scenario: Preco muda depois

- **GIVEN** procedimento realizado a R$ 100
- **WHEN** admin muda preco do catalogo para R$ 120
- **THEN** procedimento antigo segue R$ 100

### Requirement: Catalogo de procedimentos por unidade

Catalogo SHALL ter codigo unico por unidade, nome, preco padrao e servico agendavel opcional. Unidade odonto nova SHALL receber catalogo padrao editavel. So admin da unidade escreve.

#### Scenario: Codigo repetido

- **GIVEN** codigo `REST01` na unidade
- **WHEN** admin cria outro `REST01`
- **THEN** 409

#### Scenario: Clinico edita catalogo

- **GIVEN** clinico da unidade
- **WHEN** tenta `PUT /api/dentistry/procedure-catalog/{id}`
- **THEN** 403 auditado

### Requirement: Plano de tratamento versionado

Plano SHALL listar itens por dente/face, quantidade, valor e ordem/etapa. Nova versao MUST NOT apagar anterior. So o autor SHALL criar versao a partir da propria; outro clinico cria plano novo com versao propria.

#### Scenario: Segunda versao do autor

- **GIVEN** plano v1 do clinico X
- **WHEN** X envia nova versao
- **THEN** v2 atual, v1 listada

### Requirement: Auditoria de acesso odonto

Toda leitura e escrita de odontograma, procedimento e plano SHALL gravar `audit.clinical_access_events` com usuario, hora, unidade, paciente opaco, recurso e acao.

#### Scenario: Leitura auditada

- **GIVEN** clinico em escopo
- **WHEN** le o odontograma
- **THEN** evento gravado, sem conteudo clinico
