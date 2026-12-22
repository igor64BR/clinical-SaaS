# login-center-background

## Por que

Login colado no topo e fundo liso. Pedido do Igor: formulario centralizado na vertical e fundo com identidade clinica.

## O que muda

- Login: card centralizado na vertical (360 e 1280 px), sobre fundo SVG proprio (verde, folha, cruz), claro e escuro.
- Card com superficie opaca: legibilidade nao depende da imagem.

## Fora

- Back-end, tokens de cor, outras telas.

## Impacto

- `front-end/src/app/pages/login/`, `front-end/public/login-bg.svg`.
- Spec: app-shell (Login na tela).
