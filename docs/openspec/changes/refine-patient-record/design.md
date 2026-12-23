## Context

Ficha atual usa card proprio de responsavel, tres icones de contato e botao "Corrigir CPF". Outline usa `accent` direto, sem token.

## Decisions

- Responsavel: reaproveitar `app-patient-list-item` com slot de rodape (status + acao). Sem segundo padrao de card.
- Lapis: CPF abre modal de corrigir CPF (`patients.change-document`). Nascimento e Celular levam a `/editar` (`patients.write`). Sem permissao, lapis nao aparece.
- Menu do telefone, uma regra de plataforma: "toque" = viewport < 768 px ou `(hover: none) and (pointer: coarse)`. Toque: `ion-action-sheet` (Ligar, Enviar WhatsApp, Cancelar). Motivo: polegar alcanca a base da tela, alvo grande, padrao nativo; `tel:` so faz sentido no aparelho. Desktop: menu ancorado no link (`role=menu`; Ligar, Enviar WhatsApp, Copiar numero). Motivo: sheet no mouse cobre a tela e afasta do contexto; `tel:` no desktop abre app de ligacao ou nada, entao Copiar numero e a saida real. Esc fecha, setas movem, foco volta ao link.
- Outline escuro: tokens `--app-color-outline-text` e `--app-color-outline-border`. Claro = valores atuais (sem regressao). Escuro = verde claro. Pares entram em `tools/contrast.mjs`.
- Abas: `app-tabs` (tablist) + `app-tab-panel`. Painel inativo fica no DOM com `hidden`, entao validacao e foco funcionam. Roving tabindex, setas, Home/End. Aba com erro mostra ponto + texto para leitor de tela.
- Formulario em abas: um `FormGroup`, um Salvar. Falha ao salvar: abre aba do primeiro campo invalido (ordem das abas) e foca o campo.
- Convertidos: paciente (Dados pessoais, Responsavel so para menor novo, Endereco); unidade (Dados, Endereco, Contato). Nao convertidos, com motivo:
  - Login: 2 campos, 1 passo. Aba so atrapalha.
  - Corrigir CPF (modal): 1 campo.
  - Busca de responsavel (guardian-picker): 1 campo de busca, nao e formulario de cadastro.
  - Convite de usuario e demais cadastros: ainda nao existem no front. Entram ja com `app-tabs` se passarem de ~6 campos.
- Lapis Nascimento e Celular abrem `/editar?focus=birthDate|mobile`. Form abre a aba do campo e foca. `focus` sai da URL ao salvar ou cancelar.
- Aba ativa some (ex.: Responsavel): `app-tabs` volta para a primeira aba valida.
- Menu de contato: `position: absolute` no host do link (fixed quebrava: ancestral com transform no ion-content deslocava o menu para a borda direita). Abre logo abaixo do link, alinhado a esquerda. Colisao: estimativa inicial + medida real depois do render; desloca para esquerda se cruza a borda direita, vira para cima perto da borda de baixo, fecha com Tab para fora, scroll e resize. Touch: WhatsApp abre na mesma aba (popup bloqueia no iOS).
- Outline desabilitado usa os mesmos tokens com opacidade em token (`--app-outline-disabled-opacity`). Foco e anel proprio, nao so o fundo do hover. Pares testados em `outline-contrast.spec.ts` e `tools/contrast.mjs`.

- Data de nascimento: mascara `appMask="date"` (dd/mm/aaaa), nao `date-time-picker` (feito para agendamento, data+hora, navegar decadas ate nascimento e lento). Conversao dd/mm/aaaa <-> yyyy-MM-dd na borda do form. Unico campo de data em formulario hoje.

## Risks

- Painel oculto com campo invalido: mitigado por indicador na aba e foco forcado.
