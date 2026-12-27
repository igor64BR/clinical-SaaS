## ADDED Requirements

### Requirement: Indicadores da unidade por periodo

`GET /api/indicators` SHALL devolver metricas da unidade ativa no periodo pedido e no periodo anterior de mesmo tamanho. Periodos: semana, mes, trimestre, semestre, ano, intervalo livre ate 366 dias.

#### Scenario: Mes com comparacao

- **WHEN** admin pede `period=month` com referencia em marco
- **THEN** resposta traz marco em `current` e fevereiro em `previous`

#### Scenario: Intervalo invalido

- **WHEN** `period=custom` sem `from`/`to` ou com mais de 366 dias
- **THEN** resposta 400 de validacao

### Requirement: Metricas operacionais e financeiras

Cada periodo SHALL trazer agendadas, realizadas, canceladas pelo paciente, canceladas pela clinica, faltas, ocupacao, receita, ticket medio e novos pacientes. Filtros opcionais por clinico e servico.

#### Scenario: Filtro por servico

- **WHEN** pedido traz `serviceId`
- **THEN** so consultas daquele servico entram nas metricas

### Requirement: Escopo por papel

Secretario SHALL ver contagens e ocupacao, sem receita e ticket. Clinico SHALL ver receita e ticket so das proprias consultas. Admin SHALL ver tudo da unidade. Paciente e conta sem papel na unidade SHALL receber 403.

#### Scenario: Secretario sem receita

- **WHEN** secretario pede indicadores
- **THEN** `revenueCents` e `averageTicketCents` vem `null`

#### Scenario: Clinico ve so a propria receita

- **WHEN** clinico pede indicadores sem filtro de clinico
- **THEN** receita conta so consultas dele e contagens contam a unidade

### Requirement: Supressao k<5

Na visao admin, periodo com menos de 5 pacientes distintos SHALL voltar metricas `null` e `suppressed = true`, com ou sem filtro. Com filtro de clinico ou servico (ou os dois), o periodo SHALL ser suprimido tambem quando o resto da unidade tiver de 1 a 4 pacientes, para impedir reconstruir o grupo por diferenca (RN-30). Com os dois filtros, o mesmo vale contra cada filtro isolado. Conta paciente com qualquer consulta no periodo.

#### Scenario: Diferenca

- **WHEN** clinico A tem 5 pacientes e clinico B tem 1, e admin filtra A
- **THEN** periodo vem suprimido

#### Scenario: Sem filtro

- **WHEN** admin ve a unidade sem filtro com 1 paciente no periodo
- **THEN** periodo vem suprimido

#### Scenario: Quatro pacientes

- **WHEN** admin filtra servico com 4 pacientes distintos no periodo
- **THEN** periodo vem suprimido

#### Scenario: Cinco pacientes

- **WHEN** admin filtra servico com 5 pacientes distintos
- **THEN** metricas aparecem

### Requirement: Filtro salvo por usuario

`GET/PUT /api/indicators/preferences` SHALL guardar periodo, clinico e servico por usuario e tenant. Tabela com RLS ENABLE + FORCE.

#### Scenario: Volta ao dashboard

- **WHEN** usuario salva `period=quarter` e depois le preferencias
- **THEN** recebe `quarter`

#### Scenario: Isolamento

- **WHEN** usuario do tenant B le preferencias
- **THEN** nao ve nada do tenant A
