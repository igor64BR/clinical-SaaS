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

Escuro: grafite neutro, sem tingir fundo de verde. Marca no escuro e preenchimento verde fundo com texto branco; verde claro so em texto pequeno (accent) e foco. Banner: so titulo e icone na cor do status; corpo em `text`.

| Token                           | Uso                               | Claro     | Escuro    |
| ------------------------------- | --------------------------------- | --------- | --------- |
| `--app-color-bg`                | Fundo da pagina                   | `#FFFFFF` | `#121314` |
| `--app-color-surface`           | Menu lateral, faixa, so-leitura   | `#F6F7F6` | `#18191B` |
| `--app-color-surface-raised`    | Popover, folha, modal             | `#FFFFFF` | `#1F2022` |
| `--app-color-text`              | Texto principal                   | `#1A1F1C` | `#E7E8E9` |
| `--app-color-text-muted`        | Apoio, legenda                    | `#4D5651` | `#A2A6AA` |
| `--app-color-border`            | Separador (decorativo)            | `#D5DAD7` | `#2C2E31` |
| `--app-color-border-strong`     | Borda de campo e controle         | `#7A847F` | `#70757A` |
| `--app-color-primary`           | Preenchimento de acao primaria    | `#1E5B40` | `#2E7350` |
| `--app-color-accent`            | Texto/icone de marca, link, ativo | `#1E5B40` | `#8DBFA3` |
| `--app-color-focus`             | Anel de foco                      | `#1E5B40` | `#8DBFA3` |
| `--app-color-destructive`       | Botao destrutivo (texto branco)   | `#A61B1B` | `#B23A33` |
| `--app-color-on-primary`        | Texto sobre primaria              | `#FFFFFF` | `#FFFFFF` |
| `--app-color-primary-subtle`    | Item ativo, secundario            | `#E3EFE8` | `#232527` |
| `--app-color-on-primary-subtle` | Texto sobre subtle                | `#163F2D` | `#E7E8E9` |

### Status

Marca verde nunca indica status. Sucesso so em badge e banner, com texto e icone.

| Status     | Claro fg / bg / border        | Escuro fg / bg / border       | Uso                                           |
| ---------- | ----------------------------- | ----------------------------- | --------------------------------------------- |
| `critical` | `#A61B1B` `#FDECEC` `#E7A3A3` | `#F0A19C` `#1E1A1A` `#5C3533` | Erro, alergia, destrutivo (icone obrigatorio) |
| `warning`  | `#7A4F00` `#FFF4DB` `#E3C17A` | `#E2C27A` `#1E1C18` `#57492B` | Aguardando, conflito                          |
| `success`  | `#0F6E3F` `#E6F6EC` `#8FCFA8` | `#8CCBA6` `#181D1A` `#34493D` | Confirmado, pago                              |
| `info`     | `#1D4F91` `#E8F0FB` `#A3BEE3` | `#9FBCE6` `#181B20` `#34425A` | Informacao neutra                             |
| `neutral`  | `#3F4743` `#EEF0EF` `#BFC6C2` | `#C3C7CB` `#1D1E20` `#3D4044` | Inativo, rascunho                             |

Tokens: `--app-status-<status>-fg|bg|border`.

## Contraste calculado

Formula WCAG 2.x de luminancia relativa, por script (nao a mao): `cd front-end && node tools/contrast.mjs` (le `src/theme`, sai com erro se algum par falhar). Cor nova ou alterada: rodar de novo e colar aqui.

| Par                                | Claro | Escuro |  Min | Resultado |
| ---------------------------------- | ----: | -----: | ---: | --------- |
| text / bg                          | 16,71 |  15,16 | 4,50 | ok        |
| text / surface                     | 15,56 |  14,34 | 4,50 | ok        |
| text-muted / bg                    |  7,59 |   7,59 | 4,50 | ok        |
| text-muted / surface               |  7,07 |   7,18 | 4,50 | ok        |
| primary fill / bg (controle)       |  8,00 |   3,26 | 3,00 | ok        |
| accent / bg                        |  8,00 |   8,96 | 4,50 | ok        |
| accent / surface                   |  7,45 |   8,47 | 4,50 | ok        |
| focus / bg                         |  8,00 |   8,96 | 3,00 | ok        |
| border-strong / bg                 |  3,86 |   4,00 | 3,00 | ok        |
| border-strong / surface            |  3,60 |   3,78 | 3,00 | ok        |
| on-primary / primary               |  8,00 |   5,70 | 4,50 | ok        |
| on-primary-subtle / primary-subtle |  9,97 |  12,54 | 4,50 | ok        |
| accent / primary-subtle            |  6,77 |   7,41 | 4,50 | ok        |
| branco / destructive               |  7,52 |   5,92 | 4,50 | ok        |
| critical fg / bg                   |  6,58 |   8,44 | 4,50 | ok        |
| warning fg / bg                    |  6,52 |   9,91 | 4,50 | ok        |
| success fg / bg                    |  5,65 |   9,12 | 4,50 | ok        |
| info fg / bg                       |  7,09 |   8,89 | 4,50 | ok        |
| neutral fg / bg                    |  8,36 |   9,81 | 4,50 | ok        |
| critical fg / page bg              |  7,52 |   9,11 | 4,50 | ok        |
| warning fg / page bg               |  7,13 |  10,83 | 4,50 | ok        |
| success fg / page bg               |  6,32 |   9,93 | 4,50 | ok        |
| info fg / page bg                  |  8,14 |   9,58 | 4,50 | ok        |
| neutral fg / page bg               |  9,57 |  10,94 | 4,50 | ok        |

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
- Raio: `--app-radius-sm` 4 px (controle), `-md` 6 px (popover), `-lg` 8 px (cartao de item de lista, topo de folha e modal), `-pill` so badge, contador, avatar.
- Densidade: `--app-row-height` e `--app-control-height` = 44 px; 40 px quando `width >= 992px` e `pointer: fine` (tablet com toque fica 44 px).
- Sombra: uma elevacao (`--app-shadow-floating`), em overlay e em cartao de item de lista.
- Item de lista = cartao, igual Pacientes (`app-patient-list-item`): `surface-raised`, `--app-radius-lg`, `--app-shadow-floating`, 12 px entre cartoes. Nunca linha com divisoria. Vale para toda lista (organizacoes, auditoria, notificacoes, financeiro, agenda, seletores). Tabela densa no desktop segue com separador 1 px.

## Movimento

`--app-motion-micro` 200 ms, `--app-motion-focus` 250 ms, `--app-motion-sheet` 300 ms; `--app-ease` ease-out. `prefers-reduced-motion: reduce` zera tudo. Skeleton estatico.

## Icones

Lucide (`@lucide/angular`), traco 1,5 px, 20 ou 24 px, `aria-hidden` por padrao. Registro so dos icones usados.

## Breakpoints

Os do Ionic: `sm` 576, `md` 768, `lg` 992, `xl` 1200. Navegacao muda em `lg` (D-64).

## Componentes (`front-end/src/app/ui/`)

| Componente              | Regra                                                                                                                                                                                                                                            |
| ----------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `app-status-badge`      | `tone` + texto obrigatorios; icone obrigatorio em `critical`.                                                                                                                                                                                    |
| `app-alert-banner`      | `tone`, titulo, corpo; `critical` nao fecha.                                                                                                                                                                                                     |
| `app-confirm-dialog`    | Servico sobre `ion-modal`. Titulo verbo + objeto, consequencia, foco inicial em Cancelar, destrutivo nunca padrao. Acao reversivel nao confirma: oferece desfazer.                                                                               |
| `app-data-table`        | Estados `loading/empty/error/ready`, selecao, linha inteira e alvo, lista empilhada abaixo de `md`, valor a direita tabular.                                                                                                                     |
| `app-field` + `appMask` | Rotulo acima, ajuda, erro com icone, marcador de obrigatorio, so-leitura. Mascara `cpf`, `phone`, `cep` com teclado numerico, sem dependencia.                                                                                                   |
| `app-date-time-picker`  | Calendario mensal proprio + grade 24 h; estados livre, ocupado (riscado + texto), selecionado, bloqueado, hoje, foco; setas, Home/End, PageUp/PageDown; folha no toque, popover no desktop. Sem `ion-datetime`. `dateOnly`: so data, dd/mm/aaaa. |
| `app-time-wheel`        | Roda de hora e minuto, `scroll-snap`, item 44 px, 5 linhas. Duas `listbox` com `option`; setas, Home/End, PageUp/PageDown. So horarios livres existem na roda. So celular/tablet (< 992 px).                                                     |
| `app-time-input`        | Desktop: campo HH:mm digitavel com mascara + lista dos horarios livres (combobox, setas/Enter/Esc). Fora da lista = erro, valor anterior fica.                                                                                                   |
| `app-time-field`        | Escolhe por breakpoint D-64: roda < 992 px, campo >= 992 px. Usar este nas telas.                                                                                                                                                                |
| `app-segmented`         | Escolha exclusiva de 2 a 4 opcoes (`radiogroup`), setas movem, alvo >= 44 px.                                                                                                                                                                    |
| `app-action-bar`        | Acoes primarias fixas no rodape, acima da barra de abas, safe-area, botoes >= 44 px.                                                                                                                                                             |

Select e checkbox: `ion-select` (popover) dentro de `app-field` e `ion-checkbox`; `select` e `input type=checkbox` nativos proibidos em formulario.

Barra inferior: abas de largura igual (`flex: 1 1 0`), ativo com barra de 2 px no topo + accent + peso 600, sem caixa; `min-height` 56 px + safe-area.

Botoes: icone + rotulo usam `--app-button-icon-gap` (8 px). Cabecalho de pagina em >= 992 px: `padding-top` `--app-space-6`. Primario `fill="solid"` (um por tela), secundario `color="secondary"`, terciario `fill="clear"`; raio 4 px, sem caixa alta.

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
