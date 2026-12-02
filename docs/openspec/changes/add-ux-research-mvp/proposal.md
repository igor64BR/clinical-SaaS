## Why

Front tem so a home. Antes de tela real, falta base de UX: quem usa, por onde anda, como navega, que cara tem. RNF-USA-01..04 e RNF-USA-07 pedem mobile-first, WCAG 2.2 AA, Nielsen e tema claro/escuro. Decisoes D-60 a D-72 (grill-me etapa 4).

## What Changes

- `docs/ux/` nasce com:
  - `personas.md`: proto-personas dos 5 papeis. Hipotese marcada `[H]`, valida apos MVP.
  - `jornadas.md`: mapa de jornada de UC-01, UC-02, UC-03, UC-05, UC-08.
  - `arquitetura-informacao.md`: mapa de telas e navegacao por papel. Tabs no mobile, split-pane no desktop.
  - `wireframes.md`: wireframe baixa fidelidade (Markdown/Mermaid) das telas das 5 jornadas, 360 px primeiro.
  - `design-system.md`: tokens, tema Ionic claro/escuro, contraste AA calculado.
- `docs/wireframes/mvp.excalidraw`: wireframe estrutural oficial, mobile e desktop (D-72).
  - `README.md`: indice e regra de uso.
- Registro de decisoes ganha D-60 a D-71.
- `docs/handoffs/` sai do repo (D-71).
- Nova spec `ux-foundation`: regras que toda tela real futura cumpre.

## Capabilities

### New Capabilities

- `ux-foundation`: artefatos de UX, navegacao por papel, design system e tema.

### Modified Capabilities

Nenhuma.

## Impact

- Requisitos: RNF-USA-01, RNF-USA-02, RNF-USA-03, RNF-USA-04, RNF-USA-07 (base documental; prova em tela vem nas changes de tela). UC-01, UC-02, UC-03, UC-05, UC-08 desenhados.
- Arquivos: so `docs/`. Nenhum codigo de app muda.

## Fora de escopo

- Tela real, tema aplicado em `styles.scss`, MSW (D-67).
- Playwright (D-68). Build nativo na CI (D-69).
- Entrevista com usuario real (D-61).
- Jornadas de UC-04, UC-06, UC-07, UC-09, UC-10, UC-11.
