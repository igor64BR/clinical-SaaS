# Design system

Fonte humana dos tokens (D-98; substitui a paleta e a forma da D-97; D-66 tema). Codigo em `front-end/src/theme/`. Nome de token em en-US.
Personalidade clinico-operacional: densa, legivel, confiavel. Toque acolhedor so na area do paciente (change propria).

## Principios

- Mobile-first: 360 px primeiro (RNF-USA-01). Layout cresce por breakpoint.
- WCAG 2.2 AA (D-32): texto >= 4,5:1; borda de controle, icone informativo e foco >= 3:1; alvo >= 44 x 44 px no toque (RNF-USA-03).
- Cor nunca e o unico sinal. Status sempre tem texto; `critical` tem icone.
- Visual unico em iOS, Android e web: `mode: 'ios'` fixo no Ionic, achatado por variavel CSS e `::part` em `src/theme/ionic.css`.
- Proibido: gradiente, vidro, sombra colorida, cartao dentro de cartao, botao pilula, cor literal fora de `src/theme`, emoji.

## Camadas de token

Semantico (`--app-*`) -> Ionic (`--ion-*`). Componente consome so semantico. Cor literal so em `src/theme` (stylelint).

## Cor

| Token                           | Uso                             | Claro     | Escuro    |
| ------------------------------- | ------------------------------- | --------- | --------- |
| `--app-color-bg`                | Fundo da pagina                 | `#FFFFFF` | `#111412` |
| `--app-color-surface`           | Menu lateral, faixa, so-leitura | `#F6F7F6` | `#181C1A` |
| `--app-color-surface-raised`    | Popover, folha, modal           | `#FFFFFF` | `#1F2421` |
| `--app-color-text`              | Texto principal                 | `#1A1F1C` | `#E6EAE7` |
| `--app-color-text-muted`        | Apoio, legenda                  | `#4D5651` | `#A3ADA8` |
| `--app-color-border`            | Separador (decorativo)          | `#D5DAD7` | `#2E3531` |
| `--app-color-border-strong`     | Borda de campo e controle       | `#7A847F` | `#6E7A74` |
| `--app-color-primary`           | Acao, link, foco, item ativo    | `#1E5B40` | `#7FC79F` |
| `--app-color-on-primary`        | Texto sobre primaria            | `#FFFFFF` | `#0B2116` |
| `--app-color-primary-subtle`    | Item ativo, secundario          | `#E3EFE8` | `#1D3A2B` |
| `--app-color-on-primary-subtle` | Texto sobre subtle              | `#163F2D` | `#CFEBDB` |

### Status

Marca verde nunca indica status. Sucesso so em badge e banner, com texto e icone.

| Status     | Claro fg / bg / border        | Escuro fg / bg / border       | Uso                                           |
| ---------- | ----------------------------- | ----------------------------- | --------------------------------------------- |
| `critical` | `#A61B1B` `#FDECEC` `#E7A3A3` | `#FF9B95` `#3A1615` `#7A2C29` | Erro, alergia, destrutivo (icone obrigatorio) |
| `warning`  | `#7A4F00` `#FFF4DB` `#E3C17A` | `#F2C561` `#33270C` `#6E5520` | Aguardando, conflito                          |
| `success`  | `#0F6E3F` `#E6F6EC` `#8FCFA8` | `#6FD69A` `#11301F` `#2D6A45` | Confirmado, pago                              |
| `info`     | `#1D4F91` `#E8F0FB` `#A3BEE3` | `#93B9F0` `#14243A` `#33507A` | Informacao neutra                             |
| `neutral`  | `#3F4743` `#EEF0EF` `#BFC6C2` | `#C4CCC8` `#242A27` `#4A534E` | Inativo, rascunho                             |

Tokens: `--app-status-<status>-fg|bg|border`.

## Contraste calculado

Formula WCAG 2.x de luminancia relativa, por script (nao a mao): `cd front-end && node tools/contrast.mjs` (le `src/theme`, sai com erro se algum par falhar). Cor nova ou alterada: rodar de novo e colar aqui.

| Par                                | Claro | Escuro |  Min | Resultado |
| ---------------------------------- | ----: | -----: | ---: | --------- |
| text / bg                          | 16,71 |  15,26 | 4,50 | ok        |
| text / surface                     | 15,56 |  14,17 | 4,50 | ok        |
| text-muted / bg                    |  7,59 |   8,03 | 4,50 | ok        |
| text-muted / surface               |  7,07 |   7,46 | 4,50 | ok        |
| primary / bg                       |  8,00 |   9,33 | 4,50 | ok        |
| primary / surface                  |  7,45 |   8,67 | 4,50 | ok        |
| border-strong / bg                 |  3,86 |   4,15 | 3,00 | ok        |
| border-strong / surface            |  3,60 |   3,85 | 3,00 | ok        |
| on-primary / primary               |  8,00 |   8,50 | 4,50 | ok        |
| on-primary-subtle / primary-subtle |  9,97 |   9,78 | 4,50 | ok        |
| primary / primary-subtle           |  6,77 |   6,25 | 4,50 | ok        |
| critical fg / bg                   |  6,58 |   7,95 | 4,50 | ok        |
| warning fg / bg                    |  6,52 |   9,01 | 4,50 | ok        |
| success fg / bg                    |  5,65 |   8,02 | 4,50 | ok        |
| info fg / bg                       |  7,09 |   7,77 | 4,50 | ok        |
| neutral fg / bg                    |  8,36 |   8,93 | 4,50 | ok        |
| critical fg / page bg              |  7,52 |   9,16 | 4,50 | ok        |
| warning fg / page bg               |  7,13 |  11,42 | 4,50 | ok        |
| success fg / page bg               |  6,32 |  10,38 | 4,50 | ok        |
| info fg / page bg                  |  8,14 |   9,22 | 4,50 | ok        |
| neutral fg / page bg               |  9,57 |  11,32 | 4,50 | ok        |

`border` (separador) e borda de status sao decorativos: o status sempre tem texto. Controle usa `border-strong` (>= 3:1).

## Tipografia

Inter variavel embarcada (`@fontsource-variable/inter`, latin, `font-display: swap`), fallback `system-ui, sans-serif`.

| Token                |                         Tamanho | Peso | Uso                                       |
| -------------------- | ------------------------------: | ---: | ----------------------------------------- |
| `--app-font-title`   |                           20 px |  600 | Unico titulo da pagina                    |
| `--app-font-section` |                           13 px |  600 | Rotulo de secao (caixa normal, cor muted) |
| `--app-font-body`    |                           15 px |  400 | Texto                                     |
| `--app-font-table`   |                           14 px |  400 | Tabela                                    |
| `--app-font-label`   |                           13 px |  500 | Rotulo de campo                           |
| `--app-font-caption` |                           12 px |  400 | Legenda, ajuda                            |
| `--app-font-field`   | 16 px (14 px desktop com mouse) |  400 | Texto do campo; 16 evita zoom no iOS      |

Numero tabular (`tabular-nums`) em hora, data, CPF, telefone, valor e contador. Valor monetario em tabela alinha a direita.

## Espaco, forma, densidade

- Espaco base 4 px: `--app-space-1..8` = 4, 8, 12, 16, 24, 32, 48, 64. Margem lateral 16 px ate 576 px; 24 px acima.
- Raio: `--app-radius-sm` 4 px (controle), `-md` 6 px (cartao, popover), `-lg` 8 px (so topo de folha e modal), `-pill` so badge, contador, avatar.
- Densidade: `--app-row-height` e `--app-control-height` = 44 px; 40 px quando `width >= 992px` e `pointer: fine` (tablet com toque fica 44 px).
- Sombra: uma elevacao (`--app-shadow-floating`), so em overlay. Lista sem inset, separador 1 px cheio.

## Movimento

`--app-motion-micro` 200 ms, `--app-motion-focus` 250 ms, `--app-motion-sheet` 300 ms; `--app-ease` ease-out. `prefers-reduced-motion: reduce` zera tudo. Skeleton estatico.

## Icones

Lucide (`@lucide/angular`), traco 1,5 px, 20 ou 24 px, `aria-hidden` por padrao. Registro so dos icones usados.

## Breakpoints

Os do Ionic: `sm` 576, `md` 768, `lg` 992, `xl` 1200. Navegacao muda em `lg` (D-64).

## Componentes (`front-end/src/app/ui/`)

| Componente              | Regra                                                                                                                                                                                                           |
| ----------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `app-status-badge`      | `tone` + texto obrigatorios; icone obrigatorio em `critical`.                                                                                                                                                   |
| `app-alert-banner`      | `tone`, titulo, corpo; `critical` nao fecha.                                                                                                                                                                    |
| `app-confirm-dialog`    | Servico sobre `ion-modal`. Titulo verbo + objeto, consequencia, foco inicial em Cancelar, destrutivo nunca padrao. Acao reversivel nao confirma: oferece desfazer.                                              |
| `app-data-table`        | Estados `loading/empty/error/ready`, selecao, linha inteira e alvo, lista empilhada abaixo de `md`, valor a direita tabular.                                                                                    |
| `app-field` + `appMask` | Rotulo acima, ajuda, erro com icone, marcador de obrigatorio, so-leitura. Mascara `cpf`, `phone`, `cep` com teclado numerico, sem dependencia.                                                                  |
| `app-date-time-picker`  | Calendario mensal proprio + grade 24 h; estados livre, ocupado (riscado + texto), selecionado, bloqueado, hoje, foco; setas, Home/End, PageUp/PageDown; folha no toque, popover no desktop. Sem `ion-datetime`. |

Botoes: primario `fill="solid"` (um por tela), secundario `color="secondary"`, terciario `fill="clear"`; raio 4 px, sem caixa alta.

## Navegacao

- Abaixo de `lg`: bottom bar e cabecalho compacto com titulo de 20 px; sem titulo grande.
- `lg`+: menu lateral (`surface`) e barra superior lisa.
- Item ativo (menu e aba): barra de 2 px na borda inicial + `primary-subtle`, texto na cor da marca, sem pilula. Linha 40 px.
- Nome da organizacao quebra em ate 2 linhas (`overflow-wrap`), sem reticencias.
- Destino sem tela real nao aparece no menu nem nas abas.

## Foco e tema

- Anel de foco: 2 px `--app-color-primary`, afastamento 2 px, visivel em todo controle.
- Tema (D-66): segue `prefers-color-scheme`; escolha `system | light | dark` persiste por usuario. Classe `ion-palette-dark` no `html` + tokens acima.

## Campo no modo iOS

Rotulo vive em `app-field`, fora da caixa. `ion-input`/`ion-select` sem rotulo interno; a caixa (borda `border-strong` 1 px, altura `--app-control-height`, foco 2 px) vem de `src/theme/ionic.css` por classes publicas e `::part`.
