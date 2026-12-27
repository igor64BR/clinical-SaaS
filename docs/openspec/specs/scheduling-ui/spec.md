# scheduling-ui Specification

## Purpose

Telas da agenda para equipe: calendario, marcar, remarcar, cancelar, expediente e excecoes, sem dado clinico.

## Requirements

### Requirement: Calendario da agenda

Equipe com `scheduling.read` SHALL ver consultas da unidade ativa em visao dia, semana e mes, no fuso da unidade, filtrando por clinico e status. Canceladas MUST ficar ocultas por padrao. Item MUST NOT mostrar dado clinico.

#### Scenario: Dia vazio

- **GIVEN** clinico sem consulta na data D
- **WHEN** secretario abre agenda do dia D
- **THEN** mostra "Nenhuma consulta neste dia" e acao Nova consulta

#### Scenario: Fuso da unidade

- **GIVEN** unidade em America/Sao_Paulo e aparelho em UTC
- **WHEN** consulta 12:00Z aparece
- **THEN** exibe 09:00

### Requirement: Marcar consulta

Equipe SHALL criar consulta escolhendo paciente, servico, clinico habilitado e horario livre da disponibilidade. Conflito 409 MUST avisar e recarregar horarios livres.

#### Scenario: Horario tomado no meio

- **GIVEN** secretario com horario 09:00 escolhido
- **WHEN** salvar retorna 409
- **THEN** aviso de horario ocupado e lista de horarios recarregada sem 09:00

### Requirement: Acoes da consulta

Detalhe SHALL mostrar so acoes validas pela RN-01. Cancelar MUST pedir motivo.

#### Scenario: Consulta cancelada

- **GIVEN** consulta cancelada
- **WHEN** equipe abre detalhe
- **THEN** nenhuma acao de mudanca de status aparece

### Requirement: Tela de expediente

Admin SHALL editar expediente e excecoes de qualquer clinico; clinico so os proprios; secretario MUST ver so leitura.

#### Scenario: Secretario abre expediente

- **GIVEN** secretario da unidade
- **WHEN** abre expediente
- **THEN** campos so leitura, sem botao salvar

### Requirement: Agenda atualiza sozinha

Agenda e Minha agenda SHALL recarregar ao receber `agendaChanged` da unidade ativa para o dia mostrado, com debounce de 500 ms, e ao reconectar. Sem conexao por mais de 10 s SHALL mostrar aviso discreto.

#### Scenario: Outra sessao cria consulta

- **GIVEN** secretaria com agenda de hoje aberta
- **WHEN** outra sessao cria consulta hoje na mesma unidade
- **THEN** consulta aparece sem recarregar pagina

#### Scenario: Outro dia

- **GIVEN** agenda mostrando amanha
- **WHEN** chega `agendaChanged` de hoje
- **THEN** agenda nao recarrega

### Requirement: Minha agenda compacta

Minha agenda no 360 SHALL ter titulo com data ("Minha agenda · Qua, 23 dez"), navegacao compacta Anterior, Hoje, Proximo, controle segmentado Dia/Semana/Mes e linhas com chevron. Expediente e Mostrar canceladas SHALL ficar em menu. Na visao Dia de hoje, consulta em curso SHALL ter marcador "Agora".

#### Scenario: Agora

- **GIVEN** consulta 09:00–09:30 e hora 09:10
- **WHEN** Minha agenda do dia abre
- **THEN** a linha mostra "Agora"

#### Scenario: Menu

- **GIVEN** 360 px
- **WHEN** usuario abre menu de opcoes
- **THEN** ve Expediente e Mostrar canceladas

### Requirement: Expediente ao lado de Nova consulta

No desktop, Expediente SHALL ficar agrupado a direita, junto de Nova consulta (D-CLI-02).

#### Scenario: Cabecalho desktop

- **GIVEN** 1280 px
- **WHEN** agenda abre
- **THEN** Expediente e Nova consulta estao adjacentes no canto direito do cabecalho

### Requirement: Horario por roda

Nova consulta SHALL escolher horario em `app-time-wheel` com so os horarios livres de `GET /availability`. Data SHALL ser dd/mm/aaaa. Servico e Profissional SHALL usar `ion-select` em `app-field`.

#### Scenario: So horarios validos

- **GIVEN** livres 09:00, 09:30, 10:00
- **WHEN** roda abre
- **THEN** horas listadas 09 e 10; minutos de 09: 00 e 30

### Requirement: Consulta em tres zonas

Consulta SHALL ter contexto no topo (paciente, data e hora pt-BR, servico, situacao), links no meio e acoes primarias em `app-action-bar`. Links Prontuario, Odontograma e Evolucao desta consulta SHALL aparecer so com `medical-records.read`. Secretaria MUST NOT ver link clinico. Cancelar SHALL passar por `confirm-dialog`.

#### Scenario: Secretaria

- **GIVEN** usuario sem `medical-records.read`
- **WHEN** consulta abre
- **THEN** sem links clinicos; barra mostra Confirmar, Remarcar, Cancelar

#### Scenario: Clinico

- **GIVEN** consulta confirmada e usuario clinico
- **WHEN** consulta abre
- **THEN** barra mostra Falta e Marcar realizada

### Requirement: Minhas consultas do paciente

Paciente SHALL ver as proprias consultas, proximas e passadas, no fuso da unidade, com servico, clinico, unidade e status. Tela MUST NOT mostrar dado clinico nem consulta de outro paciente.

#### Scenario: Paciente sem consultas

- **GIVEN** paciente ligado sem consulta
- **WHEN** abre Minhas consultas
- **THEN** mostra "Voce ainda nao tem consultas" e acao Nova consulta

#### Scenario: Conta sem cadastro ligado

- **GIVEN** conta de paciente sem cadastro no tenant
- **WHEN** abre Minhas consultas
- **THEN** API responde 403 e tela pede para falar com a clinica

### Requirement: Paciente marca consulta

Paciente SHALL marcar escolhendo servico, unidade, clinico e horario livre de `/me/availability`, com revisao antes de confirmar. Resultado MUST dizer se ficou confirmada ou aguardando confirmacao. Conflito 409 MUST avisar e recarregar horarios.

#### Scenario: Unidade exige confirmacao

- **GIVEN** politica aguardando confirmacao
- **WHEN** paciente confirma horario livre
- **THEN** tela diz que a clinica vai confirmar

#### Scenario: Horario tomado no meio

- **GIVEN** horario some antes de confirmar
- **WHEN** API responde 409
- **THEN** aviso e lista de horarios recarregada

### Requirement: Paciente cancela ou remarca pela tela

Paciente SHALL cancelar (com confirmacao) ou remarcar consulta futura. Remarcar MUST avisar que o pagamento acompanha a consulta. Resposta 422 `self-service-notice` MUST mostrar aviso de prazo, esconder cancelar/remarcar e oferecer so contato com a clinica.

#### Scenario: Fora do prazo

- **GIVEN** consulta dentro da antecedencia minima
- **WHEN** paciente tenta cancelar
- **THEN** aviso "fale com a clinica" e acoes de mudar somem

#### Scenario: Remarca dentro do prazo

- **GIVEN** consulta daqui 48 h e antecedencia 24 h
- **WHEN** paciente escolhe novo horario livre
- **THEN** consulta mostra novo horario e mesmo status de pagamento

### Requirement: Politica de agenda na tela da unidade

Admin com `units.manage` SHALL editar modo do autoagendamento e antecedencia minima (0 a 168 h) da unidade. Fora da faixa MUST bloquear salvar com mensagem no campo. Sem permissao MUST NOT ver a tela.

#### Scenario: Antecedencia invalida

- **GIVEN** admin digita 200
- **WHEN** tenta salvar
- **THEN** campo mostra "Use de 0 a 168 horas" e nada e enviado

#### Scenario: Secretario

- **GIVEN** secretario da unidade
- **WHEN** navega pela unidade
- **THEN** nao ve Politica de agenda
