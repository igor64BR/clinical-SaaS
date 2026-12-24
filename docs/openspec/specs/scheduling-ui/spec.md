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
