## Context

Ionic 9 standalone, Angular signals, Transloco. Sem `src/theme`. `provideIonicAngular()` sem `mode`: cada plataforma pega o default do Ionic. Shell ja tem `ion-menu` (`lg`+) e `ion-tab-bar` (abaixo de `lg`).

## Decisions

- **Base `mode: 'ios'` em todas as plataformas.** Menos ornamento (sem ripple, sem sombra de botao, sem maiuscula) que `md`; reestilizar a partir dele custa menos. Comportamentos nativos que dependem de plataforma (voltar do Android, haptics, teclado) vem do Capacitor, nao do `mode`.
- **Camadas de token:** primitivos (`--ds-petrol-50..900`, `--ds-gray-0..950`) -> semanticos (`--app-color-*`, `--app-radius-*`, `--app-space-*`, `--app-motion-*`, `--app-font-*`) -> mapeamento Ionic (`--ion-*`). Componente so consome semantico.
- **Arquivos:** `src/theme/tokens.css` (primitivos + semanticos claro), `tokens.dark.css` (`.ion-palette-dark`), `ionic.css` (mapeamento + overrides globais por parte/variavel CSS), `motion.css`. Importados em `styles.scss`.
- **Override pelo contrato publico do Ionic** (variaveis CSS e `::part`). Proibido `::ng-deep` e seletor de classe interna do Ionic.
- **Rotulo flutuante:** `ion-input`/`ion-textarea`/`ion-select` com `fill="outline"` e `label-placement="floating"`, ajustados por variavel (altura 52, raio 8, transicao 250 ms). Sem componente proprio de campo.
- **Lucide:** `lucide-angular` com registro so dos icones usados (tree-shaking). Wrapper `app-icon` padroniza tamanho 20/24 e traco 1,5, `aria-hidden` por padrao.
- **Skeleton:** `ion-skeleton-text` sem `animated`; componente `app-skeleton-list` por formato de tela.
- **Estado vazio/erro:** componentes `app-empty-state` e `app-error-state` (icone, titulo, texto, acao opcional).
- **Titulo grande abaixo de `lg`:** `ion-header collapse="condense"` (padrao iOS) no conteudo; tela raiz sem toolbar visivel, tela interna com toolbar minima de voltar.
- **Vitrine `/design`:** rota carregada so quando `!environment.production`; secoes por componente, alternador claro/escuro; Playwright captura 360/1280 x claro/escuro.
- **axe:** `@axe-core/playwright` nas paginas da jornada e na vitrine; regras WCAG 2.2 AA; falha quebra a CI.
- **Fonte:** `@fontsource-variable/inter` empacotada no build (funciona offline no Capacitor), `font-display: swap`, subset latin.

## Risks / Trade-offs

- `mode: 'ios'` no Android: gestos de swipe-back do iOS ficam ativos; desligar `swipeBackEnabled` no Android para nao conflitar com o voltar do sistema.
- Paleta nova muda tabela de contraste da D-65: recalcular todos os pares e registrar em `docs/ux/design-system.md`.
- Inter adiciona ~100 KB ao bundle inicial; aceito (D-97).
