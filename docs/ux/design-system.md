# Design system

Base de tokens do MVP (D-65, D-66). Paleta proposta: azul-petroleo + neutros. Sujeita a aprovacao do Igor no Gate 2.
Nome de token em en-US. Implementacao futura: `front-end/src/theme/` mapeando para variaveis do Ionic.

## Principios

- Mobile-first: 360 px primeiro (RNF-USA-01). Layout cresce por breakpoint, nunca encolhe do desktop.
- WCAG 2.2 AA (D-32): texto >= 4,5:1; borda de controle, icone informativo e foco >= 3:1; alvo >= 44 x 44 px (RNF-USA-03).
- Cor nunca e o unico sinal. Status sempre tem texto.
- Sobriedade de saude: uma cor de marca, neutros frios, estado (perigo, sucesso, aviso) so quando ha estado.

## Cor

| Token                           | Uso                                   | Claro     | Escuro    | Ionic                          |
| ------------------------------- | ------------------------------------- | --------- | --------- | ------------------------------ |
| `--app-color-bg`                | Fundo da pagina                       | `#FFFFFF` | `#0E1416` | `--ion-background-color`       |
| `--app-color-surface`           | Cartao, folha, menu lateral           | `#F3F6F7` | `#172024` | `--ion-item-background` etc.   |
| `--app-color-text`              | Texto principal                       | `#172126` | `#E4ECEE` | `--ion-text-color`             |
| `--app-color-text-muted`        | Texto de apoio, legenda               | `#4B5A61` | `#A5B4BA` | `--ion-color-medium`           |
| `--app-color-border`            | Borda de campo e controle             | `#7B8A90` | `#6F8188` | `--ion-border-color`           |
| `--app-color-primary`           | Acao primaria, link, aba ativa, foco  | `#0F5C6E` | `#62C4D8` | `--ion-color-primary`          |
| `--app-color-on-primary`        | Texto sobre primaria                  | `#FFFFFF` | `#04272F` | `--ion-color-primary-contrast` |
| `--app-color-primary-subtle`    | Fundo de item selecionado, chip ativo | `#D6ECF1` | `#0F4553` | -                              |
| `--app-color-on-primary-subtle` | Texto sobre fundo selecionado         | `#0A3F4C` | `#CDEBF2` | -                              |
| `--app-color-danger`            | Erro, acao destrutiva, alerta clinico | `#B3261E` | `#FF8A80` | `--ion-color-danger`           |
| `--app-color-success`           | Confirmada, pago                      | `#1D6B3A` | `#72D193` | `--ion-color-success`          |
| `--app-color-warning`           | Aguardando, conflito                  | `#875A00` | `#F0C04C` | `--ion-color-warning`          |

Texto sobre botao de perigo/sucesso/aviso usa `--app-color-bg` do tema (branco no claro, quase preto no escuro).

## Contraste calculado

Formula WCAG 2.x de luminancia relativa. Minimo: texto 4,5:1; borda/foco 3:1.

| Par (sobre)                    | Claro bg | Claro surface | Escuro bg | Escuro surface | Minimo |
| ------------------------------ | -------: | ------------: | --------: | -------------: | -----: |
| text                           |    16,38 |         15,08 |     15,51 |          13,82 |    4,5 |
| text-muted                     |     7,16 |          6,59 |      8,70 |           7,76 |    4,5 |
| border                         |     3,57 |          3,29 |      4,58 |           4,08 |    3,0 |
| primary (link, foco)           |     7,56 |          6,96 |      9,21 |           8,20 |    4,5 |
| danger                         |     6,54 |          6,02 |      8,14 |           7,25 |    4,5 |
| success                        |     6,53 |          6,01 |      9,96 |           8,87 |    4,5 |
| warning                        |     6,01 |          5,54 |     10,93 |           9,74 |    4,5 |
| on-primary sobre primary       |     7,56 |             - |      7,79 |              - |    4,5 |
| on-primary-subtle sobre subtle |     9,37 |             - |      8,40 |              - |    4,5 |

Todo par passa. Cor nova ou alterada: recalcular a tabela (spec `ux-foundation`).

## Tipografia

- Familia: fonte do sistema (`system-ui, -apple-system, "Segoe UI", Roboto, sans-serif`). Sem download, leitura nativa em Android/iOS.
- Escala (rem, base 16 px), respeita zoom e tamanho de fonte do sistema:

| Token                | Tamanho | Linha | Peso | Uso                    |
| -------------------- | ------: | ----: | ---: | ---------------------- |
| `--app-font-title`   |   1.375 |   1.3 |  600 | Titulo da pagina       |
| `--app-font-section` |   1.125 |   1.4 |  600 | Titulo de secao/cartao |
| `--app-font-body`    |       1 |   1.5 |  400 | Texto, campo           |
| `--app-font-label`   |   0.875 |   1.4 |  500 | Rotulo de campo, aba   |
| `--app-font-caption` |  0.8125 |   1.4 |  400 | Legenda, ajuda         |

- Campo de formulario >= 16 px (evita zoom automatico no iOS).
- Numero tabular (`font-variant-numeric: tabular-nums`) em horario e valor.

## Espacamento, raio, elevacao

- Espaco base 4 px: `--app-space-1..8` = 4, 8, 12, 16, 24, 32, 48, 64.
- Margem lateral da pagina: 16 px ate 576 px; 24 px acima.
- Raio: `--app-radius-sm` 6 px (chip, campo), `--app-radius-md` 12 px (cartao, folha), `--app-radius-pill` 999 px.
- Elevacao: so folha e menu flutuante. Cartao usa borda/surface, nao sombra.

## Breakpoints

Iguais aos do Ionic: `sm` 576, `md` 768, `lg` 992, `xl` 1200. Navegacao muda em `lg` (D-64).

## Componentes base (Ionic)

| Necessidade       | Componente                              | Regra                                                  |
| ----------------- | --------------------------------------- | ------------------------------------------------------ |
| Acao primaria     | `ion-button` `fill="solid"`             | Uma por tela. Largura total no mobile.                 |
| Acao secundaria   | `ion-button` `fill="outline"`           | -                                                      |
| Acao destrutiva   | `ion-button` `color="danger"`           | Verbo explicito ("Cancelar consulta").                 |
| Campo             | `ion-input` `label-placement="stacked"` | Rotulo visivel sempre; erro abaixo, com icone e texto. |
| Escolha unica     | `ion-radio-group`                       | Ate 5 opcoes; mais que isso, `ion-select`.             |
| Horario           | `ion-chip` como botao                   | 44 px de altura.                                       |
| Status            | `ion-badge` + texto                     | Nunca so cor.                                          |
| Folha inferior    | `ion-modal` com breakpoints             | Troca de unidade, filtros.                             |
| Aviso transitorio | `ion-toast`                             | `aria-live="polite"`; erro bloqueante nunca em toast.  |

## Foco e movimento

- Anel de foco: 2 px `--app-color-primary` com 2 px de afastamento. Visivel em todo controle.
- `prefers-reduced-motion`: desliga animacao de transicao de pagina do Ionic.

## Tema (D-66)

- Padrao: segue `prefers-color-scheme`.
- Escolha em `W-CFG-01`: `system | light | dark`. Manual sobrescreve e persiste por usuario.
- Aplicacao: classe `ion-palette-dark` no `html` (paleta escura do Ionic) + tokens acima.
