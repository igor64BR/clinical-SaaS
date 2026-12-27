## ADDED Requirements

### Requirement: Indicadores da plataforma por periodo

`GET /api/platform/indicators` SHALL devolver, para super admin, metricas do intervalo `from`..`to` (max 366 dias) e do intervalo anterior de mesmo tamanho: agendadas, realizadas, canceladas paciente, canceladas clinica, faltas, receita liquida, volume de pagamentos, falhas de integracao. SHALL trazer tambem organizacoes ativas e usuarios ativos atuais. Equipe e paciente SHALL receber 403.

#### Scenario: Plataforma inteira

- **WHEN** super admin pede indicadores sem `organizationId`
- **THEN** metricas somam todas as organizacoes

#### Scenario: Intervalo invalido

- **WHEN** falta `from`/`to`, `to` antes de `from` ou mais de 366 dias
- **THEN** resposta 400 de validacao

#### Scenario: Equipe barrada

- **WHEN** admin de organizacao chama o endpoint
- **THEN** resposta 403 e registro em `audit.access_denied_events`

### Requirement: Indicadores por organizacao

Com `organizationId`, metricas SHALL contar so aquela organizacao. Organizacao desconhecida SHALL dar 404.

#### Scenario: Recorte isola organizacao

- **WHEN** super admin pede indicadores da organizacao A
- **THEN** consultas, pagamentos e falhas da organizacao B nao entram

### Requirement: Supressao k<5 nos indicadores de plataforma

Em todo recorte, periodo com menos de 5 pacientes distintos SHALL voltar metricas de consulta e receita `null` com `suppressed = true`. Resposta SHALL nunca trazer identificador de paciente.

#### Scenario: Quatro pacientes

- **WHEN** organizacao tem consultas de 4 pacientes no periodo
- **THEN** contagens de consulta e receita vem `null` e `suppressed = true`

#### Scenario: Cinco pacientes

- **WHEN** organizacao tem consultas de 5 pacientes no periodo
- **THEN** metricas vem preenchidas e `suppressed = false`

### Requirement: Falhas de integracao sem abrir notificacoes

Falhas de integracao SHALL vir de funcao `SECURITY DEFINER` que devolve so contagem de mensagens `dead`. Role `clinical_platform` SHALL seguir sem acesso a tabelas e schema `notifications`.

#### Scenario: Role sem tabela

- **WHEN** `clinical_platform` tenta `SELECT` em `notifications.outbox_messages`
- **THEN** banco nega
