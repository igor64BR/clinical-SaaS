## ADDED Requirements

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
