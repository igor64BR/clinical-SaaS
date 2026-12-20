## Why

Telas da E5.2b sairam com tema padrao do Ionic (Material antigo no desktop e Android, iOS no iPhone). Tokens da D-65 existem so no papel (`docs/ux/design-system.md`); front nunca aplicou. Visual datado e inconsistente entre plataformas. Antes de Pacientes e demais telas, sistema visual unico, moderno e minimalista, aplicado por tokens e componentes base. Estrutura e densidade dos wireframes nao mudam: so a pele.

## What Changes

- Personalidade clinico-calma (referencia Linear, Stripe Dashboard, Doctolib). Toque acolhedor so na area do paciente (ilustracao leve, copy).
- Visual proprio unico em iOS, Android e desktop. Comportamento nativo preservado por plataforma: gesto e botao voltar, folha inferior, seletor de data.
- Cor: azul-petroleo mantido como marca, escala 50-900; neutros frios; contraste WCAG 2.2 AA recalculado por par, claro e escuro com a mesma qualidade (D-66).
- Tipografia: Inter variavel embarcada (sem CDN), numeros tabulares em horario e valor.
- Forma: raio 8 px (botao, campo, chip, item selecionavel), 12 px (cartao, popover), 16 px so no topo de folha e modal. Pilula so em badge, contador e avatar. Proibido: gradiente decorativo, sombra colorida ou com brilho, cartao aninhado em cartao, botao pilula.
- Profundidade: borda 1 px; sombra difusa so em camada flutuante (folha, menu, modal, popover).
- Campo: contornado, altura 52 px, rotulo dentro do campo que sobe para a borda com animacao no foco ou com valor; rotulo e `label` real, nunca placeholder; erro e ajuda abaixo com icone e texto; texto 16 px.
- Botao: primario solido, secundario tom suave da marca, terciario so texto; 44 px mobile, 40 px desktop; sem MAIUSCULAS; sem sombra.
- Icones: Lucide, traco 1,5 px. Ionicons sai das telas.
- Movimento: 200-300 ms ease-out (200 micro, 250 rotulo/foco, 300 folha/modal/pagina). Skeleton sem brilho em todo carregamento. `prefers-reduced-motion` -> 0 ms.
- Navegacao (estrutura da D-64 mantida, troca em `lg`): abaixo de `lg` bottom bar, sem barra de navegacao no topo; titulo grande no conteudo; tela interna com linha minima voltar + titulo. Em `lg`+ menu lateral + barra superior lisa (sem sombra, linha 1 px ao rolar). Item ativo: fundo tom suave da marca, raio 8 px, icone e texto na cor da marca.
- Tokens CSS em `front-end/src/theme` mapeados para variaveis do Ionic; `mode` fixo no `provideIonicAngular` como base unica.
- Componentes base estilizados: botao, campo, select, checkbox, radio, toggle, chip, badge, cartao, lista, cabecalho, bottom bar, menu lateral, folha, modal, toast, skeleton, estado vazio, erro.
- Vitrine interna `/design` (so em dev, fora do build de producao) com todos os componentes nos dois temas.
- Reestilizar telas existentes: login, escolha de org, shell, unidades, 403.
- axe (acessibilidade automatica) na jornada Playwright, rodando na CI.

## Capabilities

### New Capabilities

- `design-system`: tokens, regras de forma/movimento/icone, componentes base, vitrine, verificacao automatica.

### Modified Capabilities

- `ux-foundation`: contraste recalculado para a paleta nova; tema escuro com paridade.

## Impact

- Requisitos: RNF-USA-01, RNF-USA-03, RNF-USA-07 (D-66), WCAG 2.2 AA (D-32).
- Decisoes: D-32, D-64 (mantida), D-65 (substitui tabela de tokens), D-66. Nova decisao: D-97 design system.
- Dependencias novas (front): `@fontsource-variable/inter`, `lucide-angular`, `@axe-core/playwright` (dev), `stylelint` + `stylelint-config-standard-scss` (dev, barra cor literal fora de `src/theme`).
- Docs: `docs/ux/design-system.md` reescrito como fonte humana dos tokens.
