# Wireframes

Padrao do projeto para wireframe (D-72): Excalidraw estrutural. Tela em tamanho real, disposicao e tamanho de elementos proximos do alvo final, icones basicos, texto de UI final em pt-BR. Estilo desenhado a mao, sem cor de marca alem dos tokens do design system.

| Arquivo                          | Conteudo                                                    |
| -------------------------------- | ----------------------------------------------------------- |
| [mvp.excalidraw](mvp.excalidraw) | 30 telas mobile (360 x 780) + 12 telas desktop (1280 x 800) |

## Como abrir

- excalidraw.com: arrastar o arquivo para a pagina.
- Obsidian (plugin Excalidraw) ou extensao Excalidraw do VS Code: abrir direto.

## Organizacao

- Uma linha por area: shell, publico e conta, paciente (agendar, cancelar), secretario, clinico, desktop.
- Cada tela e um frame com nome `W-<area>-<nn>` (mobile) ou `D-<area>-<nn>` (desktop). Mesmo ID de `docs/ux/wireframes.md`.
- Setas ligam telas na ordem das jornadas (`docs/ux/jornadas.md`).

## Regras

- Mobile primeiro (RNF-USA-01). Desktop mostra o layout a partir de 992 px: menu lateral, mestre-detalhe e dialogo no lugar de tela cheia.
- Alvo de toque 44 px, campo e botao 48 px de altura.
- Tela mudou: atualizar este arquivo na mesma change.
