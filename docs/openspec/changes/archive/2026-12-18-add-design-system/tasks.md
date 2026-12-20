## 1. Fundacao

- [x] 1.1 Registrar D-97 e reescrever `docs/ux/design-system.md` (paleta, escala, contraste recalculado claro/escuro)
- [x] 1.2 Dependencias (`@fontsource-variable/inter`, `@lucide/angular`, `@axe-core/playwright`), `npm ci` no host e container
- [x] 1.3 `src/theme` (tokens, dark, ionic, motion); `mode: 'ios'`; swipe-back off no Android

## 2. Componentes base

- [x] 2.1 Teste RED (Vitest): `app-icon`, `app-empty-state`, `app-error-state`, `app-skeleton-list`
- [x] 2.2 Implementar wrappers; overrides de botao, campo flutuante, select, checkbox, radio, toggle, chip, badge, cartao, lista, toast, folha, modal

## 3. Navegacao e cabecalho

- [x] 3.1 Shell: bottom bar e menu lateral com item ativo novo; barra superior lisa em `lg`+; titulo grande abaixo de `lg`

## 4. Vitrine

- [x] 4.1 Rota `/design` so em dev, todas as secoes, alternador de tema

## 5. Telas existentes

- [x] 5.1 Reestilizar login, escolha de org, unidades (lista e form), 403; Ionicons -> Lucide

## 6. Verificacao

- [x] 6.1 Playwright: capturas 360/1280 x claro/escuro (vitrine e telas); axe sem violacao AA
- [x] 6.2 Lint, Vitest, build, e2e na CI verdes
