## Context

Print do Igor mostra abas coladas, toolbar de 4 linhas, hora em grade, consulta vazia no meio.

## Decisions

- Barra inferior: `ion-tab-bar` mantida, estilo DS. Aba = coluna flex, `flex: 1 1 0` (largura igual), padding-inline 4 px, min-height 56 px + `env(safe-area-inset-bottom)`. Ativo: barra de 2 px no topo da aba + cor accent + peso 600, sem fundo em caixa. Motivo: mesmo vocabulário do menu lateral (barra 2 px).
- Segmentado: `app-segmented`, `role=radiogroup` com `role=radio`, setas movem seleção, alvo 44 px. Motivo: Dia/Semana/Mês é escolha exclusiva, nao navegação.
- Ações secundárias da agenda: botão "Mais opções" abre `ion-popover` (desktop) / action sheet no toque? Escolha: um só `ion-popover` com `ion-item` (Expediente link, Mostrar canceladas com `ion-checkbox`). Desktop 1280: Expediente fica visível ao lado de Nova consulta (D-CLI-02); no 360 vai ao menu.
- "Agora": na visão Dia com data = hoje, a primeira consulta cujo fim >= agora recebe rótulo "Agora" (se em curso) ou fica sob cabeçalho "Próxima". Regra pura em `scheduling-rules.ts` (TDD).
- Roda de horário (`app-time-wheel`): duas colunas (hora, minuto) com `scroll-snap-type: y mandatory`, item 44 px, 5 itens visíveis. `role=listbox` por coluna + `role=option`, `aria-selected`, `aria-activedescendant`. Setas cima/baixo, Home/End, PageUp/PageDown. Horário indisponível: opção `aria-disabled`, esmaecida, pulada por teclado e pelo snap. Entrada: lista de horários livres `HH:mm` (da API). Hora so lista horas com algum minuto livre; minuto so lista minutos livres da hora. Indisponivel nao aparece (menos ruido que item desabilitado). Rolagem programatica e instantanea: rolagem suave dispara eventos no meio do caminho e o handler leria como escolha do usuario. Ao carregar, a roda comeca no primeiro horario livre (roda nunca fica em branco). Nenhuma mudança de API.
- Data: `app-date-time-picker` ganha `dateOnly` (esconde grade de horários). Mostra dd/mm/aaaa. Min = hoje.
- Select: `ion-select` em `app-field` envolve `ion-select` (interface popover, `labelPlacement=stacked`, tokens DS). Checkbox: `ion-checkbox` envolve `ion-checkbox`.
- Consulta: `app-action-bar` fixa acima da barra de abas (slot footer do ion-content via `position: sticky; bottom: 0`), padding safe-area, botões 44 px. Papéis: ações vêm de `availableActions` + permissão. Clínico (`medical-records.read` e `scheduling.write`): Falta + Marcar realizada. Secretaria: Confirmar, Remarcar, Cancelar. Cancelar passa por `confirm-dialog`, depois pede motivo (campo já existente).
- LGPD: links de prontuário só com `medical-records.read`. Secretaria nunca vê alerta clínico nem link. Tela de consulta não carrega dado clínico; alerta clínico só quando o back-end entregar (hoje não entrega: fora desta change).
- Odontograma: a tela ainda nao existe no front (change da Odonto em curso). Link entra quando a rota existir. Hoje: Prontuario e Evolucao desta consulta (rotas existentes).
- Select e checkbox: `ion-select` (popover) em `app-field` e `ion-checkbox`, ja tematizados no DS. `app-field` passou a ignorar o input oculto do `ion-select` ao nomear o controle.
- Seletor de data `dateOnly` fecha ao escolher o dia.
- Desktop: `.app-page` ganha `padding-top: var(--app-space-6)` em lg. Token `--app-button-icon-gap: 8px` aplicado a `ion-button app-icon[slot=start]` (margin-inline-end).

## Risks

- `ion-select` popover em 360: lista curta (serviços da unidade). Aceito.
