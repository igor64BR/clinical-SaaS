## Why

DS da `add-design-system` saiu com cara de app de consumo: titulo grande, campo de 52 px, item ativo em pilula, lista inset do iOS. Falta o que tela clinica-operacional precisa: tokens de status, numero tabular, tabela/fila densa, confirmacao destrutiva, seletor de data/hora. Pacientes (E5.3) e agenda dependem disso. Refazer antes, com migracao incremental.

## What Changes

- **BREAKING (visual)** Marca nova: verde-floresta escuro, discreto (acao primaria + selecao). Azul-petroleo sai. Cor forte so em status.
- Tokens semanticos enxutos: `--app-color-{bg,surface,surface-raised,text,text-muted,border,border-strong,primary,on-primary,primary-subtle,on-primary-subtle,focus}` e status `--app-status-{critical,warning,success,info,neutral}-{fg,bg,border}`. Nomes antigos (`--app-color-danger/success/warning`, `--ds-petrol-*`) viram alias ate a ultima tela migrar, depois saem.
- Densidade: `--app-row-height` 40 px desktop / 44 px toque; `--app-control-height` igual; campo 40/44 px (fim dos 52 px).
- Tipografia operacional: 1 nivel de titulo (20 px/600) + rotulo de secao (13 px/600). Corpo 15 px, tabela 14 px, rotulo 13 px. Fim do titulo grande. `tabular-nums` em hora, data, CPF, telefone, valor, contador.
- Forma: raio 4 px controle, 6 px cartao/popover, 8 px so topo de folha/modal. Lista e campo achatados: borda 1 px, separador 1 px, sem inset. Item ativo do menu: barra de 2 px a esquerda + fundo `primary-subtle`, sem pilula.
- Campo: rotulo acima (fim do rotulo flutuante), ajuda, erro com icone, marcador de obrigatorio, estado so-leitura, mascara numerica (CPF, telefone, CEP) com `inputmode="numeric"`.
- Componentes base novos em `front-end/src/app/ui/` com todos os estados (padrao, hover, foco, ativo, desativado, carregando, vazio, erro, so-leitura):
  - `app-data-table` / fila: cabecalho fixo, status por linha, selecao, linha inteira clicavel, vira lista empilhada abaixo de `md`.
  - `app-status-badge`: cor + texto (+ icone se critico).
  - `app-alert-banner`: inline e de pagina; critico nao fecha.
  - `app-confirm-dialog`: titulo com verbo + objeto, consequencia, botao destrutivo nunca padrao; acao reversivel usa desfazer, nao confirmacao.
  - `app-date-time-picker`: data + grade de horarios 24 h, tabular, estados livre/ocupado/selecionado/bloqueado; folha no toque, popover no desktop.
- Vitrine `/design`: todas as secoes novas nos dois temas. Bug "vitrine em branco" da auditoria: nao reproduz; era captura antes do Transloco carregar. Script de captura passa a esperar o titulo.
- Reestilizar telas existentes: login, escolha de org, shell (menu, barra, popover de conta), inicio, unidades (lista vira `app-data-table`, form), 403. Nome da org em 360 px quebra em 2 linhas, sem corte.
- Migracao incremental (skill `clinic-design-system`): nesta change tokens + componentes + telas atuais; tela nova ja nasce no DS novo.

## Capabilities

### New Capabilities

Nenhuma.

### Modified Capabilities

- `design-system`: forma, campo, navegacao, tokens de status, densidade, tipografia, componentes operacionais.

## Impact

- Front: `src/theme/*`, `src/app/ui/*`, `src/app/design`, shell e paginas atuais, `pt-BR.json`.
- Docs: `docs/ux/design-system.md` (paleta, contraste recalculado), decisao D-98 (substitui paleta da D-97).
- Sem back-end, sem API, sem migration.
- E2E: capturas 360/1280 claro/escuro e axe atualizados.
