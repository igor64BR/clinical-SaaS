# Wireframes

Padrao do projeto para wireframe (D-72, D-73): Excalidraw estrutural. Tela em tamanho real, disposicao e tamanho de elementos proximos do alvo final, icones basicos, texto de UI final em pt-BR. Estilo desenhado a mao, sem cor de marca alem dos tokens do design system.

| Arquivo                                                        | Conteudo                                                                                                          |
| -------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------- |
| [mvp.excalidraw](mvp.excalidraw)                               | 164 telas mobile (360 x 780) + 74 telas desktop (1280 x 800) + 4 telas mobile em tema escuro. 242 frames no total |
| [check_coverage.py](check_coverage.py)                         | Confere requisitos, matriz e frames (stdlib). Roda da raiz: `python3 docs/wireframes/check_coverage.py`           |
| [../ux/cobertura-requisitos.md](../ux/cobertura-requisitos.md) | Matriz RF (Deve e Pode), UC e RN para telas mobile e desktop                                                      |

## Como abrir

- excalidraw.com: arrastar o arquivo para a pagina. O arquivo e grande (cerca de 8 MB): abrir tela por tela (menu de frames) ou usar o app desktop.
- Obsidian (plugin Excalidraw) ou extensao Excalidraw do VS Code: abrir direto.

## Organizacao

- Uma secao por area, titulo grande acima: acesso e sessao, configuracoes, paciente (perfil, privacidade, agendar, cancelar, remarcar, pagar, orcamento), secretario (consultas, caixa, servicos, expediente, calendarios, orcamentos), clinico (prontuario, odontograma, plano), admin (unidades, politicas, equipe, auditoria), indicadores, super admin, publico, tema escuro.
- Dentro da secao: linhas mobile primeiro, depois linhas desktop (`: desktop`). Linha longa continua em `(continua)`.
- Cada tela e um frame com nome `W-<area>-<nn>` (mobile) ou `D-<area>-<nn>` (desktop). Mesmo ID de `docs/ux/wireframes.md` e da matriz. Sufixo `-DARK` = variante escura.
- Setas ligam telas adjacentes na ordem das jornadas (`docs/ux/jornadas.md`). Frames nunca se sobrepoem.
- Desktop pode juntar varias telas mobile (mestre-detalhe, dialogo, colunas). A matriz lista qual desktop cobre cada mobile.
- Anotacao fora do aparelho (WhatsApp: `pendente de D-37`) fica abaixo do frame, nunca na UI.

## Regras

- Mobile primeiro (RNF-USA-01). Desktop mostra o layout a partir de 992 px: menu lateral, mestre-detalhe e dialogo no lugar de tela cheia.
- Alvo de toque 44 px, campo e botao 48 px de altura. Fonte minima 14.
- Estado desenhado, nao descrito: vazio, erro, carregando, desativado. Status sempre com texto.
- Secretario, admin e super admin nunca veem prontuario identificado (D-11). Indicador clinico so agregado, `dados insuficientes` abaixo de 5 (RN-30).
- Grafico tem tabela alternativa. Odontograma tem lista alternativa.
- Tela mudou: atualizar este arquivo, a matriz e `docs/ux/wireframes.md` na mesma change. `python3 docs/wireframes/check_coverage.py` precisa passar.
