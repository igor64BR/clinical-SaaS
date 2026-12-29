# Proposta: ajustes de UI do shell, abas, segmentado e respiros (22/12)

## Por quê

Ajustes do Igor (22/12), reproduzidos em 360 px com seed na `main` (602dcba):

1. Convites: segmentado Pendentes/Aceitos/Expirados/Revogados corta "Revogados" em 360 px.
2. Tab bar: "Pacient…", "Financ…" truncados. Ionic poe 14 px no `ion-label`; fonte da aba nao chega no rotulo.
3. Header: nome da org vira "Ca…". `fix-onboarding-followups` tirou a quebra por silaba, mas manteve seletor de unidade com `max-width: 55vw` e acoes com `flex-shrink: 0`: sobram 30 px para o nome.
4. Aceitar convite: bloco de infos cola no campo "Seu nome completo" (sem gap).
5. Ficha do membro: linha Numero do CRO/UF cola no texto "Conselho: CRO (...)" (`form` sem gap).

## O que muda

1. `app-segmented`: opcao nunca trunca; sem espaco, grupo rola na horizontal (opcao com largura do rotulo, sem barra visivel).
2. Tab bar: rotulo com `--app-font-caption` (12 px) direto no `ion-label`; 5 abas cabem em 360 px.
3. Header mobile: nome da org com largura minima `min(6rem, 30%)` e `flex: 1`; seletor de unidade encolhe com reticencias; sino e conta nao encolhem. Nome completo no texto (truncagem so visual) e em `title`.
4. Aceitar convite: `margin-bottom: --app-space-4` no bloco de infos.
5. Ficha do membro: `form` em coluna com `gap: --app-space-3`.

## Fora do escopo

Redesenho do header, mudanca de destinos da tab bar, novos filtros de convites.

## Riscos

So CSS/template. Sem contrato de API. Conferir 1280 claro/escuro.
