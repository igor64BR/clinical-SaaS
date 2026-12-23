# fix-scheduling-alignment

## Por que

Gate 2 da refine-scheduling-ui (ajustes 5 e 6 do Igor): em 360 a Minha agenda deixa controles jogados a esquerda; Nova consulta tem Trocar colado no nome, chevron do select colado no texto e roleta fora do centro.

## O que muda

- Minha agenda 360: nav de data ocupa linha toda (‹ borda esq., Hoje centro flex 1, › borda dir.). Segmented 3 partes iguais, 100%. Nova consulta + ⋯ nas bordas.
- Nova consulta: linha Paciente = nome a esquerda (flex 1, ellipsis), Trocar a direita.
- Todo ion-select: chevron encostado a direita (regra global do DS).
- Roleta de horario centralizada na largura.
- DS: linha de controles mobile usa largura toda.

## Impacto

- Front apenas: agenda.page, appointment-form, time-wheel, theme/ionic.css.
- Sem API, sem dado.
