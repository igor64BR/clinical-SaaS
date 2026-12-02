# Wireframes

Padrao do projeto para wireframe (D-72, D-73, D-78): Excalidraw estrutural, um arquivo por perfil mais um arquivo comum. Tela em tamanho real, disposicao e tamanho de elementos proximos do alvo final, icones basicos, texto de UI final em pt-BR. Estilo desenhado a mao, sem cor de marca alem dos tokens do design system.

| Arquivo                                          | Conteudo                                                                                                                                                                              | Mobile (360 x 780) | Desktop (1280 x 800) | Escuro |
| ------------------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -----------------: | -------------------: | -----: |
| [comum.excalidraw](comum.excalidraw)             | Telas de todos os papeis: pagina publica, busca, cadastro, login, MFA, recuperacao de senha, escolha de organizacao e unidade, convites, termos, configuracoes, notificacoes e erros. |                 30 |                   17 |      0 |
| [paciente.excalidraw](paciente.excalidraw)       | Paciente e responsavel legal: agendar, pagar, cancelar, remarcar, perfil, dependentes, convenios, cartoes, LGPD, historico, orcamento e notificacoes.                                 |                 43 |                   18 |      1 |
| [secretario.excalidraw](secretario.excalidraw)   | Secretario (admin e clinico usam as mesmas telas de operacao): agenda, pacientes, caixa, servicos, expediente, calendarios e orcamentos.                                              |                 41 |                   17 |      1 |
| [clinico.excalidraw](clinico.excalidraw)         | Clinico: agenda, prontuario, anamnese, evolucao, odontograma, plano de tratamento, receitas, anexos e indicadores proprios.                                                           |                 32 |                   14 |      1 |
| [admin.excalidraw](admin.excalidraw)             | Admin: unidades, politicas, conta de recebimento, pagina publica, equipe, registro profissional, auditoria e indicadores.                                                             |                 23 |                   10 |      1 |
| [super-admin.excalidraw](super-admin.excalidraw) | Super admin: organizacoes, painel da plataforma, acesso de suporte com motivo e auditoria da plataforma.                                                                              |                  9 |                    4 |      0 |
| **Total**                                        |                                                                                                                                                                                       |            **178** |               **80** |  **4** |

Total de frames: 262. Os numeros de mobile nao contam as variantes escuras (coluna Escuro, sufixo `-DARK`).

Outros arquivos:

- [check_coverage.py](check_coverage.py): confere requisitos, matriz e frames (stdlib). Da raiz: `python3 docs/wireframes/check_coverage.py`.
- [../ux/cobertura-requisitos.md](../ux/cobertura-requisitos.md): matriz RF (Deve e Pode), UC e RN para telas mobile e desktop, com coluna de arquivo.

## Como abrir

- excalidraw.com: arrastar o arquivo para a pagina. Arquivos tem de 0,5 a 2,3 MB: abrir um perfil por vez.
- Obsidian (plugin Excalidraw) ou extensao Excalidraw do VS Code: abrir direto.

## Organizacao

- Cada arquivo abre com um bloco de titulo: perfil, contagem, legenda de cores e links para os outros arquivos.
- Cada ID de tela vive em exatamente um arquivo. Tela de jornada compartilhada fica no perfil dono da jornada (ex.: servicos no secretario, que clinico e admin tambem usam).
- Uma secao por area, titulo grande acima. Linhas mobile primeiro, depois linhas desktop (`: desktop`). Linha longa continua em `(continua)`.
- Cada tela e um frame `W-<area>-<nn>` (mobile) ou `D-<area>-<nn>` (desktop). Mesmo ID de `docs/ux/wireframes.md` e da matriz. Sufixo `-DARK` = variante escura.
- Setas ligam telas adjacentes na ordem das jornadas (`docs/ux/jornadas.md`). Frames nunca se sobrepoem.
- Desktop pode juntar varias telas mobile (mestre-detalhe, dialogo, colunas). A matriz lista qual desktop cobre cada mobile.
- Anotacao fora do aparelho (WhatsApp: `pendente de D-37`; link wa.me) fica abaixo do frame, nunca na UI.

## Regras

- Mobile primeiro (RNF-USA-01). Desktop mostra o layout a partir de 992 px: menu lateral, mestre-detalhe e dialogo no lugar de tela cheia.
- Alvo de toque 44 px, campo e botao 48 px de altura. Fonte minima 14.
- Estado desenhado, nao descrito: vazio, erro, carregando, desativado. Status sempre com texto.
- Secretario, admin e super admin nunca veem prontuario identificado (D-11). Indicador clinico so agregado, `dados insuficientes` abaixo de 5 (RN-30).
- Grafico tem tabela alternativa. Odontograma tem lista alternativa.
- Tela mudou: atualizar o arquivo do perfil, a matriz e `docs/ux/wireframes.md` na mesma change. `python3 docs/wireframes/check_coverage.py` precisa passar.
