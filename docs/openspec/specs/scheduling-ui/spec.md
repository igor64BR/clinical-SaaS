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
