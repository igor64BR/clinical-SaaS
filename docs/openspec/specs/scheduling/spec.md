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

### Requirement: Politica de agenda da unidade

Cada unidade SHALL ter politica: modo do autoagendamento (confirmada ou aguardando confirmacao, padrao aguardando) e antecedencia minima em horas para paciente cancelar ou remarcar (0 a 168, padrao 24). So admin MUST editar. Politica MUST ficar isolada por tenant (RF-AGE-09).

#### Scenario: Unidade sem politica salva

- **GIVEN** unidade sem politica gravada
- **WHEN** admin le a politica
- **THEN** recebe aguardando confirmacao e 24 h

#### Scenario: Secretario tenta editar

- **GIVEN** secretario da unidade
- **WHEN** edita a politica
- **THEN** resposta 403 auditada

#### Scenario: Politica de outra organizacao

- **GIVEN** admin da org A
- **WHEN** le politica de unidade da org B
- **THEN** resposta 404

### Requirement: Autoagendamento do paciente

Paciente com cadastro ligado a conta SHALL marcar consulta escolhendo servico, unidade, clinico e horario livre (RF-AGE-08). Status inicial MUST seguir a politica da unidade (RF-AGE-09). Sobreposicao segue bloqueada.

#### Scenario: Unidade confirma direto

- **GIVEN** politica com modo confirmada
- **WHEN** paciente marca horario livre
- **THEN** consulta nasce confirmada

#### Scenario: Unidade exige confirmacao

- **GIVEN** politica com modo aguardando confirmacao
- **WHEN** paciente marca horario livre
- **THEN** consulta nasce aguardando confirmacao

#### Scenario: Conta sem cadastro de paciente

- **GIVEN** conta sem cadastro de paciente no tenant
- **WHEN** tenta marcar
- **THEN** resposta 403 auditada

#### Scenario: Paciente ve so as proprias consultas

- **GIVEN** consulta de outro paciente ou de outro tenant
- **WHEN** paciente lista ou abre
- **THEN** ela nao aparece e abrir responde 404

### Requirement: Paciente cancela ou remarca

Paciente SHALL cancelar ou remarcar a propria consulta so ate a antecedencia minima da unidade (RF-AGE-13). Remarcar MUST manter a mesma consulta, e a cobranca ligada acompanha (RF-AGE-22, RN-38). Fora do prazo MUST responder 422 com codigo `self-service-notice`.

#### Scenario: Cancela dentro do prazo

- **GIVEN** antecedencia 24 h e consulta daqui 48 h
- **WHEN** paciente cancela
- **THEN** consulta vira cancelada pelo paciente e horario libera

#### Scenario: Cancela fora do prazo

- **GIVEN** antecedencia 24 h e consulta daqui 2 h
- **WHEN** paciente cancela ou remarca
- **THEN** resposta 422 `self-service-notice`

#### Scenario: Remarcacao leva o pagamento

- **GIVEN** consulta paga daqui 48 h e antecedencia 24 h
- **WHEN** paciente remarca para horario livre
- **THEN** mesma consulta com novo horario e a cobranca segue ligada a ela

### Requirement: Opcoes de autoagendamento do paciente

Paciente ligado SHALL listar em `GET /api/scheduling/me/options` unidades ativas da organizacao, com servicos agendaveis e clinicos habilitados (id e nome so). Papel paciente nao tem permissao de catalogo, unidade nem agenda: sem essa rota, tela nao descobre o que marcar. Rota MUST exigir `scheduling.self`, MUST NOT listar outra organizacao e MUST omitir unidade ou servico sem clinico habilitado. Lista de `/me/appointments` SHALL trazer `clinicianName`.

#### Scenario: Paciente lista opcoes

- **GIVEN** paciente ligado, unidade com servico e clinico habilitado
- **WHEN** chama `GET /api/scheduling/me/options`
- **THEN** recebe so unidades da propria organizacao, com servicos e clinicos

#### Scenario: Equipe chama rota do paciente

- **GIVEN** secretario
- **WHEN** chama a rota
- **THEN** 403
