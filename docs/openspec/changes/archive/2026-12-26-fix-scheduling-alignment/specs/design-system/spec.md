## ADDED Requirements

### Requirement: Linha de controles mobile ocupa largura

Em viewport < 576 px, linha de controles (navegacao, segmented, acoes de topo) SHALL ocupar largura toda: extremos nas bordas, controle central flex 1, segmented com partes iguais. Select SHALL mostrar chevron encostado a direita.

#### Scenario: Navegacao de data em 360

- **WHEN** usuario abre agenda em 360 px
- **THEN** botao anterior encosta na borda esquerda, proximo na direita, Hoje ocupa o meio

#### Scenario: Chevron do select

- **WHEN** select mostra valor curto
- **THEN** chevron fica na borda direita da caixa, nao colado no texto
