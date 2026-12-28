# Design: add-indicators-ui

## Decisoes (Gate 1, dono do produto)

- Destino unico `indicadores` para admin, clinico e secretario. Tab do admin troca `painel` por `indicadores`. Home do admin passa a `indicadores`.
- Periodo em `<select>` nativo dentro da barra de filtros (6 opcoes > limite de 4 do `app-segmented`). Livre abre dois campos de data (max 366 dias, validado pela API; 400 vira erro no campo).
- Card de metrica: rotulo, valor formatado (inteiro, % com 1 casa, moeda BRL), variacao `+12%`/`-5%`/`=` com icone e texto ("vs periodo anterior"). Cor so reforco: sinal e texto sempre presentes. Anterior 0 e atual >0: "novo" sem percentual.
- Grafico: barras horizontais CSS de agendadas, realizadas, canceladas paciente, canceladas clinica, faltas e novos pacientes, atual x anterior. `aria-hidden`; tabela `app-data-table` com metrica, atual, anterior, variacao e a equivalente acessivel (caption).
- 360: segmented "Grafico | Tabela"; lg (>= 992 px): os dois visiveis.
- Sheet de filtros: clinico (`/api/scheduling/clinicians`), servico (`/api/catalog/services`), periodo livre. Botoes Limpar e Aplicar. Aplicar grava preferencia.
- Suprimido: cards e grafico mostram "Dados insuficientes" com explicacao (grupo pequeno protege paciente).
- Tenant: so cliente da API; isolamento A x B e RLS ja cobertos no back (PR #98). Sem tabela nova.
