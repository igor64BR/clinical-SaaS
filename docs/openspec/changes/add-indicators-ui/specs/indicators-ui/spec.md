## ADDED Requirements

### Requirement: Tela de indicadores da unidade

Equipe com `indicators.read` SHALL ver indicadores da unidade ativa: periodo, filtros clinico e servico, cards com valor e variacao contra periodo anterior. Metrica `null` MUST NOT aparecer. Variacao MUST ter sinal e texto, nao so cor.

#### Scenario: Secretario sem receita

- **GIVEN** secretario na unidade
- **WHEN** abre Indicadores
- **THEN** ve agendadas, realizadas, canceladas, faltas, ocupacao e novos pacientes
- **AND** nao ve receita nem ticket medio

#### Scenario: Admin compara periodos

- **GIVEN** admin com mes atual e anterior
- **WHEN** abre Indicadores no periodo mes
- **THEN** cada card mostra valor atual e variacao percentual contra mes anterior

### Requirement: Grafico com tabela alternativa

Tela SHALL mostrar grafico atual x anterior e tabela equivalente acessivel (RF-IND-06). Grafico MUST ser `aria-hidden`; tabela MUST ter caption e os mesmos numeros. Em 360 alterna por controle segmentado; em lg ficam lado a lado.

#### Scenario: Leitor de tela

- **GIVEN** usuario de leitor de tela
- **WHEN** chega a area do grafico
- **THEN** le a tabela com metrica, atual, anterior e variacao

### Requirement: Filtros e preferencia

Filtros SHALL abrir em sheet em 360 e em linha em lg. Tela MUST abrir com preferencia salva do usuario e MUST gravar preferencia ao aplicar filtro.

#### Scenario: Filtro persiste

- **GIVEN** usuario aplica periodo trimestre e servico X
- **WHEN** volta a tela depois
- **THEN** tela abre em trimestre com servico X

### Requirement: Grupo pequeno suprimido

Periodo com `suppressed` SHALL mostrar "Dados insuficientes" no lugar dos valores. Tela MUST NOT mostrar zero no lugar de valor suprimido.

#### Scenario: Admin filtra servico raro

- **GIVEN** admin filtra servico com menos de 5 pacientes
- **WHEN** resultado volta suprimido
- **THEN** cards mostram "Dados insuficientes"
