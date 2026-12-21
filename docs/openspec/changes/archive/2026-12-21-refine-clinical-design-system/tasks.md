## 1. Fundacao

- [x] 1.1 Registrar D-98 (paleta verde, densidade, forma); reescrever `docs/ux/design-system.md` com contraste por script
- [x] 1.2 `src/theme`: tokens novos claro/escuro, status, densidade, raio; alias dos nomes antigos
- [x] 1.3 `theme/ionic.css`: lista achatada, campo rotulo acima, botao 4 px, item ativo com barra

## 2. Componentes (TDD, Vitest)

- [x] 2.1 `app-status-badge` e `app-alert-banner` (RED -> GREEN)
- [x] 2.2 `app-confirm-dialog` (foco inicial em cancelar, texto com objeto e consequencia)
- [x] 2.3 `app-data-table` (estados, selecao, lista empilhada < `md`)
- [x] 2.4 Campo: rotulo, ajuda, erro, obrigatorio, so-leitura; diretiva `appMask`
- [x] 2.5 `app-date-time-picker` (calendario, slots, teclado, folha/popover)

## 3. Vitrine

- [x] 3.1 `/design` com secoes novas e todos os estados, dois temas

## 4. Telas

- [x] 4.1 Shell (menu, barra, popover de conta, org em 360 px), inicio, 403; esconder destino nao construido (delta app-shell)
- [x] 4.2 Login, escolha de org
- [x] 4.3 Unidades: lista em `app-data-table`, form no campo novo
- [x] 4.4 Remover alias e `--ds-petrol-*`; stylelint barra nome antigo

## 5. Verificacao

- [x] 5.1 Script de captura espera conteudo; prints 360/1280 claro/escuro (vitrine + telas) com DB recem semeado
- [x] 5.2 axe AA sem violacao; lint, Vitest, build, e2e na CI verdes
