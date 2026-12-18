# Design system

Fonte humana dos tokens (D-97; substitui tabela da D-65; D-66 tema). Codigo em `front-end/src/theme/`. Nome de token em en-US.
Personalidade clinico-calma (Linear, Stripe Dashboard, Doctolib). Toque acolhedor so na area do paciente.

## Principios

- Mobile-first: 360 px primeiro (RNF-USA-01). Layout cresce por breakpoint.
- WCAG 2.2 AA (D-32): texto >= 4,5:1; borda de controle, icone informativo e foco >= 3:1; alvo >= 44 x 44 px (RNF-USA-03).
- Cor nunca e o unico sinal. Status sempre tem texto.
- Visual unico em iOS, Android e web: `mode: 'ios'` fixo no Ionic. Comportamento nativo (voltar, folha, seletor de data) vem da plataforma.
- Proibido: gradiente decorativo, sombra colorida ou com brilho, cartao dentro de cartao, botao pilula, cor literal fora de `src/theme`.

## Camadas de token

Primitivo (`--ds-petrol-*`, `--ds-gray-*`) -> semantico (`--app-*`) -> Ionic (`--ion-*`). Componente consome so semantico.

## Cor

Escala marca (azul-petroleo):

| Token             |     Valor | Token             |     Valor |
| ----------------- | --------: | ----------------- | --------: |
| `--ds-petrol-50`  | `#EEF8FA` | `--ds-petrol-500` | `#2A8499` |
| `--ds-petrol-100` | `#D6ECF1` | `--ds-petrol-600` | `#1B7186` |
| `--ds-petrol-200` | `#A5DCE8` | `--ds-petrol-700` | `#0F5C6E` |
| `--ds-petrol-300` | `#62C4D8` | `--ds-petrol-800` | `#0F4553` |
| `--ds-petrol-400` | `#3FA3B8` | `--ds-petrol-900` | `#04272F` |

Neutros frios: `--ds-gray-0` `#FFFFFF`, 50 `#F3F6F7`, 100 `#E4ECEE`, 400 `#A5B4BA`, 500 `#7B8A90`, 600 `#6F8188`, 700 `#4B5A61`, 900 `#172126`, 925 `#172024`, 950 `#0E1416`.

Semanticos:

| Token                           | Uso                                   | Claro     | Escuro    | Ionic                          |
| ------------------------------- | ------------------------------------- | --------- | --------- | ------------------------------ |
| `--app-color-bg`                | Fundo da pagina                       | `#FFFFFF` | `#0E1416` | `--ion-background-color`       |
| `--app-color-surface`           | Cartao, folha, menu lateral           | `#F3F6F7` | `#172024` | `--ion-item-background`        |
| `--app-color-text`              | Texto principal                       | `#172126` | `#E4ECEE` | `--ion-text-color`             |
| `--app-color-text-muted`        | Texto de apoio, legenda               | `#4B5A61` | `#A5B4BA` | `--ion-color-medium`           |
| `--app-color-border`            | Borda de campo e controle             | `#7B8A90` | `#6F8188` | `--ion-border-color`           |
| `--app-color-primary`           | Acao primaria, link, aba ativa, foco  | `#0F5C6E` | `#62C4D8` | `--ion-color-primary`          |
| `--app-color-on-primary`        | Texto sobre primaria                  | `#FFFFFF` | `#04272F` | `--ion-color-primary-contrast` |
| `--app-color-primary-subtle`    | Fundo de item selecionado, secundario | `#D6ECF1` | `#0F4553` | -                              |
| `--app-color-on-primary-subtle` | Texto sobre fundo selecionado         | `#0A3F4C` | `#CDEBF2` | -                              |
| `--app-color-danger`            | Erro, acao destrutiva, alerta clinico | `#B3261E` | `#FF8A80` | `--ion-color-danger`           |
| `--app-color-success`           | Confirmada, pago                      | `#1D6B3A` | `#72D193` | `--ion-color-success`          |
| `--app-color-warning`           | Aguardando, conflito                  | `#875A00` | `#F0C04C` | `--ion-color-warning`          |

Texto sobre botao de perigo/sucesso/aviso usa `--app-color-bg` do tema.

## Contraste calculado

Formula WCAG 2.x de luminancia relativa, calculada por script (nao a mao). Minimo: texto 4,5:1; borda/foco 3:1.

| Par (sobre)          | Claro bg | Claro surface | Escuro bg | Escuro surface | Minimo |
| -------------------- | -------: | ------------: | --------: | -------------: | -----: |
| text                 |    16,38 |         15,08 |     15,51 |          13,82 |    4,5 |
| text-muted           |     7,16 |          6,59 |      8,70 |           7,76 |    4,5 |
| border               |     3,57 |          3,29 |      4,58 |           4,08 |    3,0 |
| primary (link, foco) |     7,56 |          6,96 |      9,21 |           8,20 |    4,5 |
| danger               |     6,54 |          6,02 |      8,14 |           7,25 |    4,5 |
| success              |     6,53 |          6,01 |      9,96 |           8,87 |    4,5 |
| warning              |     6,01 |          5,54 |     10,93 |           9,74 |    4,5 |

Pares com fundo proprio:

| Par                                       |              Claro |              Escuro | Minimo |
| ----------------------------------------- | -----------------: | ------------------: | -----: |
| on-primary sobre primary                  |               7,56 |                7,79 |    4,5 |
| on-primary-subtle sobre primary-subtle    |               9,37 |                8,40 |    4,5 |
| primary sobre primary-subtle (secundario) |               6,17 |                5,21 |    4,5 |
| bg sobre danger / success / warning       | 6,54 / 6,53 / 6,01 | 8,14 / 9,96 / 10,93 |    4,5 |

Todo par passa nos dois temas. Cor nova ou alterada: recalcular a tabela (spec `ux-foundation`).

## Tipografia

- Familia: Inter variavel (`@fontsource-variable/inter`, subset latin, `font-display: swap`), embarcada, sem CDN. Fallback `system-ui, sans-serif`.
- Escala (rem, base 16 px):

| Token                    | Tamanho | Linha | Peso | Uso                                       |
| ------------------------ | ------: | ----: | ---: | ----------------------------------------- |
| `--app-font-large-title` |    1.75 |   1.3 |  700 | Titulo grande no conteudo, abaixo de `lg` |
| `--app-font-title`       |   1.375 |   1.3 |  600 | Titulo da pagina                          |
| `--app-font-section`     |   1.125 |   1.4 |  600 | Titulo de secao/cartao                    |
| `--app-font-body`        |       1 |   1.5 |  400 | Texto, campo                              |
| `--app-font-label`       |   0.875 |   1.4 |  500 | Rotulo de campo, aba                      |
| `--app-font-caption`     |  0.8125 |   1.4 |  400 | Legenda, ajuda                            |

- Campo >= 16 px. Numero tabular (`font-variant-numeric: tabular-nums`) em horario e valor.

## Espacamento, raio, profundidade

- Espaco base 4 px: `--app-space-1..8` = 4, 8, 12, 16, 24, 32, 48, 64.
- Margem lateral: 16 px ate 576 px; 24 px acima.
- Raio: `--app-radius-sm` 8 px (botao, campo, chip, item selecionavel), `--app-radius-md` 12 px (cartao, popover), `--app-radius-lg` 16 px (so topo de folha e modal), `--app-radius-pill` 999 px (so badge, contador, avatar).
- Profundidade: borda 1 px. Sombra difusa (`--app-shadow-floating`) so em folha, menu, modal, popover.

## Movimento

- `--app-motion-micro` 200 ms; `--app-motion-focus` 250 ms (rotulo, foco); `--app-motion-sheet` 300 ms (folha, modal, pagina). Easing `--app-ease` = `cubic-bezier(0, 0, 0.2, 1)` (ease-out).
- `prefers-reduced-motion: reduce` -> todas as duracoes 0 ms.
- Skeleton estatico, sem brilho, em todo carregamento.

## Icones

Lucide (`@lucide/angular`; `lucide-angular` nao suporta Angular 22), traco 1,5 px, 20 ou 24 px, `aria-hidden` por padrao. Registro so dos icones usados. Ionicons sai das telas.

## Breakpoints

Iguais aos do Ionic: `sm` 576, `md` 768, `lg` 992, `xl` 1200. Navegacao muda em `lg` (D-64).

## Componentes base (Ionic)

| Necessidade       | Componente                                                | Regra                                                         |
| ----------------- | --------------------------------------------------------- | ------------------------------------------------------------- |
| Acao primaria     | `ion-button` `fill="solid"`                               | Uma por tela. Largura total no mobile.                        |
| Acao secundaria   | `ion-button` `fill="solid"` `color="secondary"`           | Tom suave da marca. Terciaria: `fill="clear"`, so texto.      |
| Acao destrutiva   | `ion-button` `color="danger"`                             | Verbo explicito ("Cancelar consulta").                        |
| Campo             | `ion-input` `fill="outline"` `label-placement="floating"` | 52 px; rotulo e `label` real; erro abaixo, com icone e texto. |
| Escolha unica     | `ion-radio-group`                                         | Ate 5 opcoes; mais que isso, `ion-select`.                    |
| Horario           | `ion-chip` como botao                                     | 44 px de altura.                                              |
| Status            | `ion-badge` + texto                                       | Nunca so cor.                                                 |
| Folha inferior    | `ion-modal` com breakpoints                               | Troca de unidade, filtros.                                    |
| Aviso transitorio | `ion-toast`                                               | `aria-live="polite"`; erro bloqueante nunca em toast.         |

## Foco e movimento

- Anel de foco: 2 px `--app-color-primary` com 2 px de afastamento. Visivel em todo controle.
- `prefers-reduced-motion`: desliga animacao de transicao de pagina do Ionic.

## Tema (D-66)

- Padrao: segue `prefers-color-scheme`.
- Escolha em `W-CFG-01`: `system | light | dark`. Manual sobrescreve e persiste por usuario.
- Aplicacao: classe `ion-palette-dark` no `html` (paleta escura do Ionic) + tokens acima.

## Navegacao (batch B)

- Abaixo de `lg`: bottom bar, sem toolbar no topo da tela raiz; titulo grande no conteudo (`.app-page__title`). Linha de contexto fina (organizacao, unidade, conta) acima do conteudo, sem titulo nem voltar. Tela interna: linha minima voltar + titulo (`app-inner-header`).
- `lg`+: menu lateral (fundo `surface`) e barra superior lisa; linha de 1 px so apos rolar o conteudo.
- Item ativo (menu e aba): fundo `--app-color-primary-subtle`, raio 8 px, texto/icone `--app-color-primary`.

## Campo no modo iOS

`fill="outline"` so existe no modo md do Ionic. Com `mode: 'ios'` fixo, contorno, foco e subida do rotulo (250 ms) vivem em `src/theme/ionic.css` (classes publicas e `::part`). Rotulo sobe e encolhe dentro da caixa de 52 px; nao forma entalhe na borda.
