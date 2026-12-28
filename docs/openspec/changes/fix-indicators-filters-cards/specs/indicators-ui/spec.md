## ADDED Requirements

### Requirement: Layout de filtros e cards dos indicadores

Desktop (>= 992 px) SHALL mostrar Limpar e Aplicar na mesma linha dos filtros, alinhados pela base dos campos e com altura do controle. Abaixo de 992 px acoes SHALL ficar no fim do sheet. Card de metrica SHALL ser cartao flutuante do DS, sem borda. Valor monetario ate R$ 9.999.999,99 MUST caber numa linha a 360 px com 2 colunas, sem corte.

#### Scenario: Acoes na linha dos filtros

- **GIVEN** viewport 1280 px
- **WHEN** tela abre
- **THEN** Limpar e Aplicar ficam na linha de Periodo, Profissional e Servico, base alinhada

#### Scenario: Valor maximo a 360

- **GIVEN** viewport 360 px e faturamento R$ 9.999.999,99
- **WHEN** card renderiza
- **THEN** valor aparece inteiro numa linha
