## Why

Front tem so a home. Antes de tela real, falta base de UX: quem usa, por onde anda, como navega, que cara tem. RNF-USA-01..04 e RNF-USA-07 pedem mobile-first, WCAG 2.2 AA, Nielsen e tema claro/escuro. Decisoes D-60 a D-79 (grill-me etapa 4).

## What Changes

- `docs/ux/` nasce com:
  - `personas.md`: proto-personas dos 5 papeis. Hipotese marcada `[H]`, valida apos MVP.
  - `jornadas.md`: mapa de jornada de UC-01, UC-02, UC-03, UC-05, UC-08.
  - `arquitetura-informacao.md`: mapa de telas e navegacao por papel. Tabs no mobile, split-pane no desktop.
  - `wireframes.md`: wireframe baixa fidelidade (Markdown/Mermaid) das telas das 5 jornadas, 360 px primeiro.
  - `design-system.md`: tokens, tema Ionic claro/escuro, contraste AA calculado.
- `docs/wireframes/{comum,paciente,secretario,clinico,admin,super-admin}.excalidraw`: wireframe estrutural oficial e completo, um arquivo por perfil mais comum (D-72, D-73, D-78). Todo RF Deve e Pode (130), UC-01 a UC-11 e RN visiveis na UI, em mobile e desktop, mais 4 telas em tema escuro. WhatsApp desenhado como canal opcional, pendente de D-37.
  - `README.md`: indice e regra de uso.
  - `check_coverage.py`: confere requisitos, matriz e frames.
- `docs/ux/cobertura-requisitos.md`: matriz de rastreio RF/UC/RN para telas mobile e desktop.
- Registro de decisoes ganha D-60 a D-79. Requisitos ganham RF-PAG-16, RF-ORG-09, RF-PAC-18, RF-IAM-16, RF-CAT-07, RF-CAT-08 (Deve) e RF-IAM-03 cita Facebook (D-74).
- `docs/handoffs/` sai do repo (D-71).
- Nova spec `ux-foundation`: regras que toda tela real futura cumpre.

## Capabilities

### New Capabilities

- `ux-foundation`: artefatos de UX, navegacao por papel, design system e tema.

### Modified Capabilities

Nenhuma.

## Impact

- Requisitos: RNF-USA-01, RNF-USA-02, RNF-USA-03, RNF-USA-04, RNF-USA-07 (base documental; prova em tela vem nas changes de tela). UC-01 a UC-11 desenhados (D-73). Todo RF Deve e Pode tem tela ou marca `sem tela (backend)` na matriz.
- Arquivos: so `docs/`. Nenhum codigo de app muda.

## Fora de escopo

- Tela real, tema aplicado em `styles.scss`, MSW (D-67).
- Playwright (D-68). Build nativo na CI (D-69).
- Entrevista com usuario real (D-61).
- Jornadas (mapa de jornada) de UC-04, UC-06, UC-07, UC-09, UC-10, UC-11. As telas deles existem no wireframe; so o mapa de jornada fica fora.
- RF `Poderia` e `Fora` (D-73).
