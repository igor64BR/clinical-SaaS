# notifications Specification

## Purpose

Notificacao da conta: outbox, entrega e-mail, historico in-app, hub SignalR. Eventos de tempo real so para quem pode ver.

## Requirements

### Requirement: Isolamento das notificacoes

Toda tabela do schema `notifications` SHALL ter `tenant_id` e RLS ENABLE + FORCE. Usuario MUST NOT ler notificacao de outro tenant nem de outra conta.

#### Scenario: Notificacao de outra organizacao

- **GIVEN** notificacao N do paciente P no tenant A
- **WHEN** usuario do tenant B pede `POST /api/notifications/{N}/read`
- **THEN** resposta 404

### Requirement: Outbox transacional

Modulo de origem SHALL enfileirar notificacao na mesma transacao da mudanca de dominio. Rollback MUST descartar a mensagem. Payload MUST conter so identificadores.

#### Scenario: Rollback da consulta

- **GIVEN** criacao de consulta que falha depois de enfileirar
- **WHEN** transacao faz rollback
- **THEN** nenhuma mensagem fica no outbox

### Requirement: Entrega com retry

Dispatcher SHALL entregar mensagem vencida (`deliver_after` no passado), com retry exponencial ate 5 tentativas; depois status `dead`. Mensagem MUST ser entregue no maximo uma vez por replica concorrente.

#### Scenario: SMTP fora do ar

- **GIVEN** servidor SMTP indisponivel
- **WHEN** dispatcher tenta 5 vezes
- **THEN** mensagem fica `dead` e nenhum dado pessoal vai para o log

### Requirement: E-mail sem dado clinico

E-mail transacional SHALL ir sempre ao e-mail do paciente. Assunto e corpo MUST NOT conter dado clinico nem nome de servico ou procedimento.

#### Scenario: Consulta agendada

- **GIVEN** consulta de "Canal" criada para paciente com e-mail
- **WHEN** dispatcher envia
- **THEN** Mailpit recebe e-mail com data, unidade e clinico, sem a palavra "Canal"

### Requirement: Lembretes

Criar consulta SHALL agendar lembretes 24 h e 2 h antes do inicio. Remarcar MUST trocar os lembretes; cancelar MUST descartar. Lembrete com horario ja passado MUST NOT ser criado.

#### Scenario: Consulta cancelada

- **GIVEN** consulta com lembretes pendentes
- **WHEN** secretario cancela
- **THEN** nenhum lembrete e enviado

### Requirement: Recibo de pagamento

Pagamento registrado e estorno SHALL enfileirar recibo por e-mail ao paciente, com valor e meio, sem nome de servico.

#### Scenario: Estorno parcial

- **GIVEN** pagamento de R$ 100,00
- **WHEN** secretario estorna R$ 40,00
- **THEN** paciente recebe e-mail de estorno de R$ 40,00

### Requirement: Historico in-app

Conta destinataria SHALL listar as proprias notificacoes (paginado), ver contador de nao lidas e marcar uma ou todas como lidas. Sem conta vinculada, paciente MUST receber so e-mail.

#### Scenario: Marcar todas como lidas

- **GIVEN** paciente com 3 nao lidas
- **WHEN** pede `POST /api/notifications/read-all`
- **THEN** `unread-count` devolve 0

### Requirement: Tempo real

Hub `/hubs/notifications` SHALL exigir token valido e colocar a conexao nos grupos da propria conta e da unidade ativa. Equipe SHALL receber `agendaChanged` (so unidade e data) quando consulta da unidade muda. Conexao MUST NOT entrar em grupo de outro tenant.

#### Scenario: Secretaria ve agenda mudar

- **GIVEN** secretaria conectada na unidade U
- **WHEN** clinico agenda consulta em U
- **THEN** secretaria recebe `agendaChanged` com U e a data

### Requirement: Grupo de unidade so para equipe

Hub SHALL adicionar conexao em `unit:{tid}:{uid}` so se conta for equipe na unidade. Paciente SHALL entrar so em `account:{sub}`.

#### Scenario: Paciente

- **GIVEN** paciente conectado com tenant da clinica
- **WHEN** consulta da unidade muda
- **THEN** paciente nao recebe `agendaChanged`

### Requirement: Aviso de estorno devido a equipe

Cancelamento pela clinica com pago - estornado > 0 SHALL enfileirar `payment.refund_due` na mesma transacao, sem paciente, com `unit_id` e payload so com `appointmentId`, `unitId` e `amountCents` (RN-31). Dispatcher SHALL publicar `refundDue` em tempo real so no grupo da unidade, sem e-mail e sem historico. Sem dinheiro retido MUST NOT gerar o aviso.

#### Scenario: Aviso sem dado do paciente

- **WHEN** a clinica cancela consulta com R$ 40,00 retidos
- **THEN** outbox tem `payment.refund_due` sem `patient_id` com `amountCents = 4000`

#### Scenario: Sem pagamento

- **WHEN** a clinica cancela consulta sem pagamento
- **THEN** nenhum `payment.refund_due`

### Requirement: E-mails de recuperacao e convite

Recuperacao de senha SHALL enviar e-mail em segundo plano, sem tenant, com link `{AppBaseUrl}/redefinir-senha?token=...`. Convite de equipe SHALL ir pela outbox do tenant com link `{AppBaseUrl}/aceitar-convite?token=...`. E-mails MUST NOT trazer dado clinico, e e-mail e token MUST NOT ir para log.

#### Scenario: Convite enfileirado

- **WHEN** admin cria convite
- **THEN** mensagem `team.invitation` fica pendente na outbox do tenant com o token no payload

#### Scenario: Recuperacao enviada

- **GIVEN** conta existente
- **WHEN** forgot
- **THEN** e-mail com o link de redefinicao chega ao endereco da conta
