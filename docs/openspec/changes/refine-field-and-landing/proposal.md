# refine-field-and-landing

## Por que

Gate 2 de refine-clinical-design-system (PR #21): Igor pediu campo outlined com rotulo flutuante. Perfis sem destino construido (paciente, secretaria, clinico, super admin) caem na 403 ao entrar: erro de fluxo, nao de permissao. Menu lateral largo demais. Botao primario alto demais no desktop.

## O que muda

- Campo: caixa outlined, rotulo dentro. Rotulo sobe e corta borda no foco ou com valor (padrao Material outlined). Mantem mode ios, altura 40/44 px, ajuda, erro, obrigatorio, so-leitura, mascara.
- Navegacao: entrada sem destino construido abre tela Inicio neutra (org e unidade ativa, frase curta). 403 fica so para rota digitada sem permissao.
- Menu lateral >= lg: largura fixa 240 px.
- Botao primario: 40 px em >= lg, 44 px no toque.

## Fora

- Telas de dominio novas. Back-end. Tokens de cor.

## Impacto

- `front-end/src/app/ui/` (campo), `theme/ionic.css`, shell (rotas, menu), i18n, e2e Playwright, vitrine `/design`.
- Specs: design-system (Campo, Navegacao), app-shell (Shell filtrado por permissao).
