# Proposta: fix-indicators-filters-cards

## Por quê

Ajustes do Igor (27/12) nos Indicadores apos PR #104. Desktop: Limpar e Aplicar soltos numa linha abaixo dos filtros. Cards de metrica ainda flat (borda), fora da regra de cartao flutuante do DS.

## O que muda

1. Desktop (>= 992 px): Limpar e Aplicar na mesma linha dos filtros, alinhados pela base dos campos, altura do controle (40 px). 360: segue no sheet, barra de acoes no fim.
2. Cards de metrica viram cartao flutuante do DS (`surface-raised`, raio lg, sombra floating, sem borda).
3. Valor ate R$ 9.999.999,99 cabe numa linha a 360 (2 colunas), sem corte. Tab bar de 5 itens sem truncar rotulo.

## Fora de escopo

Back, metricas, outras telas.

## Impacto

Spec `indicators-ui`. So front.
