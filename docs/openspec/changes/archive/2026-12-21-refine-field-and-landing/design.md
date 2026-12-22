# Design

## Campo outlined

- Rotulo `label` real (por `for`/`id`), absoluto dentro da caixa, centro vertical, cor `text-muted`.
- Flutuante (foco OU valor OU so-leitura com valor): rotulo sobe para borda superior, 12 px, fundo `surface` cortando borda (padding 0 4 px). Transicao 120 ms; `prefers-reduced-motion` sem transicao.
- Obrigatorio: `*` no rotulo + `aria-required`. Erro: borda e rotulo `status-critical-fg`, icone + texto abaixo, `aria-invalid` + `aria-describedby`. Ajuda abaixo.
- Altura `--app-control-height` (40 desktop / 44 toque). Texto 16 px no toque (sem zoom iOS).
- Implementacao: componente proprio em `ui/` sobre `input` nativo. `ion-input` floating em mode ios nao corta borda; override por seletor profundo e fragil. `appMask` continua no input.
- Rotulo nunca some: e o nome acessivel. Placeholder nunca vira rotulo.

## Inicio neutro

- Rota `app/inicio`. Destino padrao do shell = primeiro destino construido permitido; nenhum -> `inicio`.
- `inicio` exige so sessao, sem permissao. Fora do menu quando ha outro destino.
- Conteudo: titulo "Inicio", org e unidade ativa, frase curta. Sem ilustracao.

## Menu e botao

- `ion-split-pane` `--side-width` e `--side-max-width` 240 px.
- Token `--app-button-height`: 40 px em >= lg, 44 px no toque. Botao primario usa.
