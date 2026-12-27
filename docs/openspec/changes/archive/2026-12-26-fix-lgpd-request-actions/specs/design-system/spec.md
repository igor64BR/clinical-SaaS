## ADDED Requirements

### Requirement: Barra de acoes final

Acao final de pagina de detalhe SHALL ficar em `app-action-bar`. Abaixo de `lg` a barra SHALL ficar fixa embaixo, largura toda, botoes com mesma largura (flex 1). Em `lg`+ SHALL alinhar a direita com botoes na largura do texto. Primaria SHALL ser o ultimo botao (direita); secundaria ou destrutiva a esquerda. Acao de navegacao (abrir outra tela) MUST NOT ficar na barra; SHALL ser link no card.

#### Scenario: Pedido LGPD em 360

- **WHEN** secretaria abre pedido aberto em 360 px
- **THEN** Recusar pedido e Concluir pedido ficam lado a lado, mesma largura, fixos embaixo

#### Scenario: Pedido LGPD em 1280

- **WHEN** secretaria abre pedido aberto em 1280 px
- **THEN** barra alinha a direita com Recusar antes de Concluir e Abrir ficha do paciente fica como link no card
