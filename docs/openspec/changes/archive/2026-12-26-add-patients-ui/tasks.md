## 1. Base

- [x] 1.1 `PatientsService` sobre cliente gerado + testes
- [x] 1.2 Rotas, guards e destino no shell + teste do menu

## 2. Telas

- [x] 2.1 Lista com busca, paginacao e estados (TDD)
- [x] 2.2 Ficha com responsaveis, Ligar/WhatsApp
- [x] 2.3 Formulario cadastro/edicao com mascara e erro por campo
- [x] 2.4 Bloco responsavel para menor (escolher / cadastrar na hora)
- [x] 2.5 Corrigir CPF e conferir documento com confirmacao
- [x] 2.6 Textos em `pt-BR.json`

## 3. Evidencia

- [x] 3.1 Playwright: secretario cadastra menor com responsavel; clinico sem corrigir CPF; busca por nome/CPF/celular
- [x] 3.2 axe claro/escuro; prints 360/1280 claro/escuro
- [x] 3.3 lint, test, build, `openspec validate --all --strict`

## Ajustes do Gate 2

- [x] 5.1 Tela inicial por papel (secretario Pacientes, clinico Agenda, admin Painel; fallback Inicio) + delta app-shell
- [x] 5.2 Ficha: icones inline telefone / WhatsApp / editar (44 px, aria-label); so botao Corrigir CPF
- [x] 5.3 Item da lista: variante A (card flutuante com sombra); selo Menor inline a direita do nome; B/C/D descartadas
- [x] 5.4 Lista sem termo = recentes paginados com rolagem infinita (cliente gerado apos t_ef48ab60); remove lista da sessao
