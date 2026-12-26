# fix-lgpd-request-actions

## Por que

Ajuste 11 do Igor: detalhe do Pedido LGPD tem botoes soltos embaixo do card, em duas linhas, larguras diferentes.

## O que muda

- Abrir ficha do paciente vira link secundario no rodape do card.
- Acoes finais (Recusar, Concluir ou Anonimizar) vao para `app-action-bar`: 360 fixa embaixo, largura toda, botoes iguais; `lg`+ alinhada a direita, botoes largura do texto. Recusar a esquerda da primaria.
- DS: regra de barra de acoes (vale para Consulta tambem).

## Impacto

- Front apenas: request-detail.page, action-bar.component.
- Sem API, sem dado.
