## Context

DS atual (D-97): petroleo, raio 8/12/16, campo flutuante 52 px, titulo grande abaixo de `lg`, `mode: 'ios'`. Decisoes do Igor 18/12: linha 40 px desktop / 44 px toque; marca nova verde; manter `mode: 'ios'` achatando lista e campo; date/time picker completo; DS antes de Pacientes.

## Goals / Non-Goals

Goals: tela clinica-operacional legivel, densa, confiavel; status semantico; prevencao de erro em acao destrutiva; migracao sem big bang.
Non-Goals: trocar Ionic, mudar navegacao da D-64, area do paciente (toque acolhedor fica para change propria), tema por clinica.

## Decisions

### D1. Paleta (D-98, substitui cor da D-97)

Marca verde-floresta dessaturado, longe do verde de sucesso (sucesso so em badge/banner, sempre com texto + icone). Vermelho descartado: colide com critico.

| Token                 | Claro     | Escuro    |
| --------------------- | --------- | --------- |
| bg                    | `#FFFFFF` | `#111412` |
| surface               | `#F6F7F6` | `#181C1A` |
| surface-raised        | `#FFFFFF` | `#1F2421` |
| text                  | `#1A1F1C` | `#E6EAE7` |
| text-muted            | `#4D5651` | `#A3ADA8` |
| border (separador)    | `#D5DAD7` | `#2E3531` |
| border-strong (campo) | `#7A847F` | `#6E7A74` |
| primary / focus       | `#1E5B40` | `#7FC79F` |
| on-primary            | `#FFFFFF` | `#0B2116` |
| primary-subtle        | `#E3EFE8` | `#1D3A2B` |
| on-primary-subtle     | `#163F2D` | `#CFEBDB` |

Status (fg / bg / border):

| Status   | Claro                         | Escuro                        |
| -------- | ----------------------------- | ----------------------------- |
| critical | `#A61B1B` `#FDECEC` `#E7A3A3` | `#FF9B95` `#3A1615` `#7A2C29` |
| warning  | `#7A4F00` `#FFF4DB` `#E3C17A` | `#F2C561` `#33270C` `#6E5520` |
| success  | `#0F6E3F` `#E6F6EC` `#8FCFA8` | `#6FD69A` `#11301F` `#2D6A45` |
| info     | `#1D4F91` `#E8F0FB` `#A3BEE3` | `#93B9F0` `#14243A` `#33507A` |
| neutral  | `#3F4743` `#EEF0EF` `#BFC6C2` | `#C4CCC8` `#242A27` `#4A534E` |

Contraste (script WCAG 2.x, nao a mao):

| Par                        | Claro | Escuro | Min |
| -------------------------- | ----: | -----: | --: |
| text / bg                  | 16,71 |  15,26 | 4,5 |
| text-muted / surface       |  7,07 |   7,46 | 4,5 |
| primary / surface          |  7,45 |   8,67 | 4,5 |
| border-strong / surface    |  3,60 |   3,85 | 3,0 |
| on-primary / primary       |  8,00 |   8,50 | 4,5 |
| on-primary-subtle / subtle |  9,97 |   9,78 | 4,5 |
| critical fg / bg           |  6,58 |   7,95 | 4,5 |
| warning fg / bg            |  6,52 |   9,01 | 4,5 |
| success fg / bg            |  5,65 |   8,02 | 4,5 |
| info fg / bg               |  7,09 |   7,77 | 4,5 |
| neutral fg / bg            |  8,36 |   8,93 | 4,5 |

`border` (separador) e borda de status sao decorativos: status sempre tem texto. Controle usa `border-strong` (>= 3:1).

### D2. Escala

- Tipo: titulo 20/600, secao 13/600 (caixa normal, cor muted), corpo 15, tabela 14, rotulo 13/500, legenda 12. Campo 16 no toque (evita zoom iOS), 14 no desktop.
- Espaco base 4 px (mantido). Raio: `--app-radius-sm` 4 px, `-md` 6 px, `-lg` 8 px (topo de folha/modal), pill so badge/avatar.
- Densidade: `--app-row-height`, `--app-control-height` = 44 px; >= 992 px e ponteiro fino (`pointer: fine`) = 40 px.
- Sombra: 1 elevacao, so overlay.

### D3. Ionic com `mode: 'ios'`

Override so por variavel CSS e `::part` em `theme/ionic.css`. `ion-list` sem inset, separador 1 px cheio. Campo: rotulo acima (`label-placement="stacked"` estilizado), caixa com borda `border-strong` 1 px, foco anel 2 px `focus`. Botao: raio 4 px, 40/44 px, sem caixa alta.

### D4. Componentes novos (standalone, signals, OnPush)

- `app-data-table`: entrada `columns`, `rows`, `trackBy`, `state` (`loading|empty|error|ready`), `selectable`. Abaixo de `md` renderiza lista empilhada (coluna primaria + status). Linha inteira e botao/link (alvo cheio). Valor monetario alinhado a direita, tabular.
- `app-status-badge`: `tone` + texto obrigatorio; icone obrigatorio em `critical`.
- `app-alert-banner`: `tone`, `title`, corpo; `dismissible` proibido em `critical` (lanca erro em dev).
- `app-confirm-dialog` (servico sobre `ion-modal`): `title` (verbo + objeto), `consequence`, `confirmLabel`; foco inicial no botao cancelar; destrutivo a direita/em baixo, cor critical.
- `app-date-time-picker`: calendario mensal proprio (grade 7 col, tabular) + grade de horarios 24 h; estados livre, ocupado (riscado + texto), selecionado, bloqueado, hoje, foco; teclado (setas, Home/End, PageUp/Down); folha no toque, popover no desktop. Sem `ion-datetime` (visual nao achatavel).
- Mascara: diretiva `appMask` (`cpf|phone|cep`), sem dependencia nova.

### D5. Shell

Menu lateral: item ativo com barra 2 px + `primary-subtle`, linha 40 px. Barra superior com titulo 20 px. Abaixo de `lg`: sem titulo grande; cabecalho compacto com titulo 20 px. Nome da org em 2 linhas com `overflow-wrap`, sem reticencias.

## Risks / Trade-offs

- Date picker proprio custa mais que `ion-datetime`; ganho: densidade, estados de slot, mesmo visual. Mitigacao: testes de teclado e axe.
- Aliases temporarios podem ficar para sempre: task final remove e stylelint barra nome antigo.
- Campo 40 px no desktop exige `pointer: fine`; tablet com toque fica 44 px.

## Migration Plan

1. Tokens novos + alias dos antigos. 2. Componentes + vitrine. 3. Telas atuais. 4. Remover alias. Cada passo verde no e2e; tudo nesta change porque so ha 6 telas. Rollback: reverter o merge.
