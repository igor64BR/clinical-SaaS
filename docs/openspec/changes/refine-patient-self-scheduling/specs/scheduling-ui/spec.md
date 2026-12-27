## ADDED Requirements

### Requirement: Telefone da clinica no aviso de prazo

Aviso de fora do prazo (cancelar, remarcar ou marcar) SHALL mostrar "Fale com a clinica: (DD) NNNN-NNNN" com link `tel:` quando a unidade tem telefone. Sem telefone, MUST mostrar so o aviso.

#### Scenario: Unidade com telefone

- **GIVEN** 422 `self-service-notice` com `unitPhone`
- **WHEN** aviso aparece
- **THEN** telefone formatado vira link `tel:`

### Requirement: Ano so quando nao e o corrente

Datas do paciente (Minhas consultas, Nova consulta, Remarcar) SHALL mostrar o ano so quando diferente do ano corrente. Texto em pt-BR.

#### Scenario: Consulta no ano seguinte

- **GIVEN** consulta em janeiro do ano que vem
- **WHEN** paciente abre Minhas consultas
- **THEN** data mostra o ano

#### Scenario: Consulta no ano corrente

- **GIVEN** consulta neste ano
- **WHEN** paciente abre Minhas consultas
- **THEN** data nao mostra o ano

### Requirement: Seletor de unidade na politica

Tela Politica de agenda SHALL ter seletor das unidades do admin (escondido com uma so unidade). Trocar a unidade MUST carregar e salvar a politica da unidade escolhida, sem trocar a unidade ativa.

#### Scenario: Admin troca a unidade

- **GIVEN** admin de duas unidades na tela Politica
- **WHEN** escolhe a outra unidade e salva
- **THEN** salva a politica da unidade escolhida
