# scheduling Specification

## Purpose

Agenda interna operada pela equipe: expediente por clinico e unidade, excecoes, disponibilidade pelo fuso da unidade e consultas sem sobreposicao garantida pelo banco, com isolamento por tenant.

## Requirements

### Requirement: Isolamento da agenda

Toda tabela do schema `scheduling` SHALL ter `tenant_id` e RLS ENABLE + FORCE. Usuario de um tenant MUST NOT ler nem escrever agenda de outro.

#### Scenario: Consulta de outra organizacao

- **GIVEN** consulta C no tenant A
- **WHEN** secretario do tenant B pede `GET /api/scheduling/appointments/{C}`
- **THEN** resposta 404

### Requirement: Expediente do clinico

Expediente SHALL ser por clinico por unidade, com faixas semanais (pausa = lacuna) e excecoes por data. Excecao SHALL valer para a unidade toda ou para um clinico, dia inteiro ou faixa. Admin SHALL editar qualquer expediente; clinico SHALL editar so o proprio. Rota MUST operar so na unidade ativa do token. Clinico do expediente MUST ter papel clinico na unidade.

#### Scenario: Secretario edita expediente

- **GIVEN** secretario da unidade U
- **WHEN** envia `PUT /api/scheduling/working-hours`
- **THEN** resposta 403

#### Scenario: Feriado da unidade

- **GIVEN** excecao de dia inteiro da unidade U na data D
- **WHEN** equipe pede disponibilidade de qualquer clinico de U em D
- **THEN** nenhum horario livre em D

#### Scenario: Unidade que nao e a ativa

- **GIVEN** token com unidade ativa U1
- **WHEN** pede expediente da unidade U2
- **THEN** resposta 404

#### Scenario: Clinico edita expediente de outro

- **GIVEN** clinico X e clinico Y na unidade U
- **WHEN** X altera expediente de Y sem `scheduling.manage-hours`
- **THEN** resposta 403

### Requirement: Disponibilidade interna

Disponibilidade SHALL ser expediente menos excecoes menos consultas ativas, no fuso da unidade, com passo de grade igual a duracao do servico. Horario no passado MUST NOT aparecer. Clinico MUST estar habilitado no servico na unidade.

#### Scenario: Clinico nao habilitado

- **GIVEN** clinico X nao habilitado no servico S na unidade U
- **WHEN** equipe pede disponibilidade de X para S
- **THEN** resposta 409

#### Scenario: Fuso da unidade

- **GIVEN** unidade em America/Sao_Paulo, expediente 08:00-12:00
- **WHEN** equipe pede disponibilidade do dia
- **THEN** primeiro horario livre e 11:00Z

#### Scenario: Horario ocupado some

- **GIVEN** expediente 08:00-12:00 e consulta 09:00-09:30
- **WHEN** equipe pede disponibilidade do dia
- **THEN** 09:00 nao aparece como livre

### Requirement: Consulta pela equipe

Equipe SHALL criar, remarcar, cancelar com motivo, confirmar e marcar realizada ou falta. Criacao MUST usar paciente da org, servico ativo, clinico habilitado com papel clinico, horario dentro do expediente e fora de excecao, no futuro. Fim = inicio + duracao do servico. Transicoes MUST seguir RN-01. Clinico sem `scheduling.write-unit` SHALL escrever so na propria agenda. Item de lista MUST NOT ter dado clinico.

#### Scenario: Clinico agenda para colega

- **GIVEN** clinico X sem `scheduling.write-unit`
- **WHEN** cria consulta para clinico Y
- **THEN** resposta 403

### Requirement: Sem sobreposicao

Duas consultas ativas do mesmo clinico MUST NOT se sobrepor. Banco SHALL garantir (constraint de exclusao), tambem sob concorrencia. Gravacoes concorrentes do mesmo clinico SHALL ser serializadas, e corrida MUST NOT responder 500.

#### Scenario: Conflito de horario

- **GIVEN** consulta ativa do clinico X 09:00-09:30
- **WHEN** equipe cria outra para X 09:15-09:45
- **THEN** resposta 409

#### Scenario: Corrida pelo mesmo horario

- **GIVEN** dois pedidos simultaneos para o mesmo clinico e horario
- **WHEN** ambos chegam
- **THEN** um 201 e outro 409

#### Scenario: Muitos pedidos sobrepostos simultaneos

- **GIVEN** varios pedidos simultaneos e sobrepostos para o mesmo clinico
- **WHEN** todos chegam
- **THEN** cada resposta e 201 ou 409, nenhuma 500, e o banco nao tem sobreposicao

#### Scenario: Cancelada libera horario

- **GIVEN** consulta cancelada do clinico X 09:00-09:30
- **WHEN** equipe cria outra para X 09:00-09:30
- **THEN** resposta 201

#### Scenario: Transicao invalida

- **GIVEN** consulta cancelada
- **WHEN** equipe marca realizada
- **THEN** resposta 409

### Requirement: Clinicos da unidade para agenda

Sistema SHALL listar clinicos da unidade ativa em `GET /api/scheduling/clinicians?unitId=`, so id e nome, ordem por nome, com permissao `scheduling.read`. Unidade fora do token ou de outra org SHALL responder 404. Resposta MUST NOT trazer dado clinico.

#### Scenario: Secretaria lista clinicos

- **WHEN** secretaria pede clinicos da propria unidade
- **THEN** recebe clinicos da unidade, sem secretaria nem admin

#### Scenario: Unidade de outra org

- **WHEN** usuario da org A pede clinicos da unidade da org B
- **THEN** recebe 404 e nada da org B

### Requirement: Diretorio de consultas

`Scheduling.Contracts` SHALL expor `IAppointmentDirectory` com id, unidade, paciente, servico, status e inicio da consulta, respeitando o tenant atual. Consulta de outro tenant MUST retornar ausente. Diretorio SHALL expor tambem se paciente tem ou teve consulta nao cancelada em conjunto de unidades e `IsLiveAppointmentOfPatientAsync` (consulta do paciente, da unidade, nao cancelada), para evolucao so ligar consulta valida.

#### Scenario: Consulta de outro tenant

- **GIVEN** consulta C no tenant A
- **WHEN** modulo do tenant B busca C no diretorio
- **THEN** resultado ausente

#### Scenario: Consulta so cancelada

- **GIVEN** paciente com unica consulta cancelada em U
- **WHEN** diretorio pergunta por U
- **THEN** resposta falso

#### Scenario: Consulta viva de outro paciente

- **GIVEN** consulta viva do paciente P1 na unidade U
- **WHEN** diretorio pergunta se consulta e viva de P2 em U
- **THEN** resposta falso

### Requirement: Notificacao de consulta

Criar, remarcar e cancelar consulta SHALL enfileirar notificacao ao paciente e `agendaChanged` a unidade na mesma transacao.

#### Scenario: Remarcacao

- **GIVEN** consulta confirmada
- **WHEN** secretario remarca
- **THEN** outbox recebe aviso de remarcacao e lembretes novos
