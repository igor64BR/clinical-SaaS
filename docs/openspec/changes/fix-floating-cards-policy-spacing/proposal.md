# Proposta: fix-floating-cards-policy-spacing

## Por quê

Ajustes do Igor (27/12). Regra: cartao flutuante e padrao, cartao flat (borda cinza + fundo cinza, sem sombra) nao pode existir em lugar nenhum. Varredura achou cartao flat em plataforma, pagamentos, odontologia, pagina publica, vitrine, escolhas do autoagendamento e skeleton. Politica de agenda no desktop: alerta colado no titulo do grupo, titulo colado nas opcoes, campo e Salvar colados.

## O que muda

1. Todo cartao do front vira cartao flutuante do DS: `surface-raised`, raio lg, `--app-shadow-floating`, sem borda.
2. Teste `no-flat-card.spec.ts` barra regra CSS com borda 1 px cinza + raio md/lg sem sombra. Excecao so controle de formulario (input, select, textarea, segmented, chip de horario, gatilho de seletor) e celula da grade da agenda.
3. Politica de agenda: 24 px entre grupos, 8 px rotulo -> controle, opcoes de radio em cartao flutuante (selecionada com anel accent 2 px), 12 px entre opcoes, Salvar em `app-action-bar`.
4. E2E: servico do fixture com nome realista (sem "E2E" visivel em print).

## Fora de escopo

Back, migration, nova tela.

## Impacto

Spec `design-system`. So front.
