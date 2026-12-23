> Gate 1 aprovado pelo agente por delegação do Igor, 23/12/2026. Gate 2: prints 360/1280 claro/escuro + testes.

## Why

Handoff do Igor (23/12/2026) acha UI da agenda crua. Barra inferior: abas coladas na borda, indicador em caixa apertada. Minha agenda: toolbar empilhada, muito botão solto. Nova consulta: hora em grade, data em formato americano (nativo), select e checkbox nativos. Consulta: tudo no topo, meio e base vazios. Desktop escuro: cabeçalho sem respiro, botão com ícone sem espaço, Expediente longe de Nova consulta.

## What Changes

- Shell: barra inferior para todos os papéis. Abas de largura igual, rótulo com respiro, ativo = indicador DS (barra de 2 px + cor), alvo >= 44 px, safe-area.
- Minha agenda (360): título "Minha agenda · Qua, 23 dez", navegação compacta ‹ Hoje ›, controle segmentado Dia/Semana/Mês, ações secundárias (Expediente, Mostrar canceladas) em menu, destaque "Agora", linha com chevron.
- Nova consulta: horário em roda (`app-time-wheel`, scroll-snap, teclado, leitor de tela). Só horários livres da API selecionáveis. Data em dd/mm/aaaa via `app-date-time-picker` (modo só data). Serviço e Profissional em `ion-select` em `app-field`. "Já confirmada" em `ion-checkbox`.
- Consulta (360): contexto no topo, links no meio por papel (Prontuário, Odontograma, Evolução: só papel clínico), ações primárias em barra fixa no rodapé (clínico: Falta + Marcar realizada; secretaria: Confirmar, Remarcar, Cancelar com confirm-dialog).
- Desktop: respiro no topo do cabeçalho de página (token), token de espaço ícone+rótulo em botão, Expediente agrupado à direita de Nova consulta (D-CLI-02).
- Design system: `app-time-wheel`, `app-segmented`, `app-action-bar`, tab bar, tokens (select e checkbox: `ion-select` e `ion-checkbox` do DS). Wireframes W-CLI-01, W-CLI-02, W-AGE de nova consulta.

## Fora desta change

- Back-end e contrato da API (sem mudança).
- Telas de Prontuário e Odontograma (só links).
- Regra de agenda (RN-01, disponibilidade).

## Capabilities

### Modified Capabilities

- `design-system`: roda de horário, segmentado, select, checkbox, barra de ação, tab bar, tokens.
- `scheduling-ui`: Minha agenda, Nova consulta, Consulta.
- `app-shell`: barra inferior.

## Impact

- Requisitos: RF-AGE-11, RF-AGE-14, RF-PRO-03, UC-05.
- Codigo: so `front-end/` (tema, `ui/`, shell, agenda, i18n, vitrine, e2e) e `docs/ux`.
