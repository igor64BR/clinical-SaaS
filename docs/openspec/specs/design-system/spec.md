# design-system Specification

## Purpose

Tokens, tema, componentes base, movimento, navegacao estilizada, vitrine `/design` e verificacao de acessibilidade (axe) do app em todas as plataformas.

## Requirements

### Requirement: Tokens como fonte unica

Cor, tipografia, espaco, raio, elevacao e movimento SHALL vir de tokens CSS em `front-end/src/theme`, em camadas primitivo -> semantico -> Ionic. Componente MUST consumir so token semantico. Override do Ionic MUST usar variavel CSS ou `::part`, nunca `::ng-deep`.

#### Scenario: Cor fora do token

- **GIVEN** estilo de componente com cor literal (hex, rgb)
- **WHEN** lint de estilos roda
- **THEN** lint falha

### Requirement: Visual unico entre plataformas

App SHALL ter o mesmo visual em iOS, Android e web, com `mode` unico no Ionic. Voltar do sistema, folha inferior e seletor de data SHALL manter comportamento nativo da plataforma.

#### Scenario: Botao no Android

- **GIVEN** app rodando no Android
- **WHEN** tela mostra botao primario
- **THEN** botao tem raio 8 px, sem sombra, sem MAIUSCULAS e sem ripple Material

### Requirement: Forma e profundidade contidas

Raio SHALL ser 4 px em controle, 6 px em popover, 8 px em cartao de item de lista e no topo de folha e modal. Pilula SHALL existir so em badge, contador e avatar. Sombra SHALL existir so em camada flutuante e em cartao de item de lista. Tabela densa no desktop SHALL usar separador 1 px, sem inset. Gradiente decorativo, sombra colorida e cartao aninhado MUST NOT existir.

#### Scenario: Cartao na lista

- **GIVEN** viewport 1280 px
- **WHEN** lista de unidades renderiza como tabela
- **THEN** linhas tem separador 1 px, sem inset, sem sombra

### Requirement: Campo com rotulo flutuante

Campo SHALL ser outlined (borda 1 px `border-strong`, altura `--app-control-height`, texto 16 px no toque). Rotulo SHALL ficar dentro da caixa vazia sem foco e subir cortando borda superior no foco ou com valor; MUST NOT virar placeholder. Campo SHALL ter ajuda, erro com icone, obrigatorio, so-leitura e mascara numerica em CPF, telefone e CEP. Movimento MUST respeitar `prefers-reduced-motion`.

#### Scenario: Foco em campo vazio

- **GIVEN** campo "Nome" vazio, rotulo dentro da caixa
- **WHEN** usuario foca campo
- **THEN** rotulo sobe e corta borda superior, borda ganha anel de foco, leitor de tela anuncia "Nome"

#### Scenario: Campo com valor sem foco

- **GIVEN** campo "Nome" preenchido
- **WHEN** foco sai
- **THEN** rotulo segue na borda superior

#### Scenario: Campo obrigatorio com erro

- **GIVEN** campo "Nome" obrigatorio vazio
- **WHEN** usuario tenta enviar
- **THEN** borda e rotulo na cor critica, icone e texto de erro abaixo, `aria-invalid` verdadeiro

#### Scenario: Lista de opcoes

- **GIVEN** campo "UF" sem valor
- **WHEN** usuario escolhe "SP"
- **THEN** mesma caixa outlined com seta, rotulo sobe para borda superior

#### Scenario: Mostrar senha

- **GIVEN** campo "Senha" preenchido, texto oculto
- **WHEN** usuario toca botao "Mostrar senha" (alvo 44 px)
- **THEN** texto aparece, botao vira "Esconder senha" com `aria-pressed` verdadeiro

### Requirement: Movimento e carregamento

Transicao SHALL durar 200-300 ms com ease-out. Carregamento de dado SHALL mostrar skeleton sem brilho no formato do conteudo. Com `prefers-reduced-motion`, duracao SHALL ser 0.

#### Scenario: Lista carregando

- **WHEN** lista de unidades aguarda a API
- **THEN** skeleton estatico com o formato dos itens aparece no lugar

### Requirement: Navegacao estilizada

Abaixo de `lg` (D-64) SHALL existir bottom bar e cabecalho compacto com titulo de 20 px; titulo grande MUST NOT existir. Em `lg`+ SHALL existir menu lateral de 240 px e barra superior lisa. Item ativo SHALL ter barra de 2 px na borda inicial, fundo `primary-subtle` e texto na cor da marca; pilula MUST NOT existir. Nome da organizacao MUST NOT ser cortado em 360 px. Botao primario SHALL ter 40 px em `lg`+ e 44 px no toque.

#### Scenario: Celular na tela raiz

- **GIVEN** viewport 360 px
- **WHEN** admin abre Unidades
- **THEN** cabecalho compacto "Unidades" de 20 px, bottom bar com Unidades ativo, nome da org inteiro

#### Scenario: Desktop

- **GIVEN** viewport 1280 px
- **WHEN** admin abre Unidades
- **THEN** menu lateral de 240 px, botao primario de 40 px

### Requirement: Vitrine e verificacao

Rota `/design` SHALL listar todos os componentes base nos dois temas, so fora de producao. Jornada Playwright e vitrine SHALL passar no axe (WCAG 2.2 AA) na CI.

#### Scenario: Violacao de contraste

- **GIVEN** componente com contraste abaixo de 4,5:1
- **WHEN** CI roda Playwright com axe
- **THEN** CI falha

### Requirement: Status semantico

Cor forte SHALL existir so em status `critical`, `warning`, `success`, `info`, `neutral`, cada um com tokens `fg`, `bg`, `border` nos dois temas. Status MUST ter texto; `critical` MUST ter icone. Cor da marca MUST NOT indicar status.

#### Scenario: Badge sem texto

- **GIVEN** `app-status-badge` sem texto
- **WHEN** componente renderiza em dev
- **THEN** teste falha

### Requirement: Densidade operacional

Linha de tabela e controle SHALL ter 40 px com ponteiro fino a partir de 992 px e 44 px no toque. Linha inteira SHALL ser alvo de clique. Hora, data, CPF, telefone, valor e contador SHALL usar `tabular-nums`; valor monetario em tabela SHALL alinhar a direita.

#### Scenario: Tabela no desktop

- **GIVEN** viewport 1280 px com mouse
- **WHEN** lista de unidades renderiza
- **THEN** cada linha mede 40 px e clique em qualquer ponto abre a unidade

### Requirement: Acao destrutiva confirmada

Acao irreversivel SHALL pedir confirmacao em `app-confirm-dialog` com verbo, objeto e consequencia. Botao destrutivo MUST NOT ser padrao nem ter foco inicial; foco inicial SHALL ir para cancelar. Acao reversivel MUST NOT pedir confirmacao; SHALL oferecer desfazer.

#### Scenario: Desativar unidade

- **WHEN** admin pede para desativar "Unidade Centro"
- **THEN** dialogo mostra "Desativar Unidade Centro?", a consequencia e foco em "Cancelar"

### Requirement: Alerta de pagina

`app-alert-banner` SHALL existir inline e no topo da pagina. Alerta `critical` MUST NOT ter botao de fechar.

#### Scenario: Alerta critico

- **WHEN** pagina mostra alerta critico
- **THEN** alerta tem icone, texto e nenhum botao de fechar

### Requirement: Seletor de data e hora

`app-date-time-picker` SHALL mostrar calendario mensal e, quando nao for `dateOnly`, grade de horarios 24 h com numero tabular. Data SHALL aparecer como dd/mm/aaaa. Horario SHALL ter estados livre, ocupado, selecionado e bloqueado, nunca so por cor. Calendario SHALL navegar por teclado (setas, Home/End, PageUp/PageDown). No toque SHALL abrir em folha; no desktop, em popover.

#### Scenario: Horario ocupado

- **GIVEN** horario 14:00 ocupado
- **WHEN** grade renderiza
- **THEN** 14:00 aparece desativado, com texto "ocupado" acessivel, e nao pode ser escolhido

#### Scenario: Data brasileira

- **GIVEN** data 2027-10-28 e `dateOnly`
- **WHEN** campo renderiza
- **THEN** mostra 28/10/2027

### Requirement: Item de lista em cartao

Todo item de lista SHALL ser cartao igual ao item de Pacientes: superficie `surface-raised`, raio `--app-radius-lg`, sombra `--app-shadow-floating`, 12 px entre cartoes. Lista MUST NOT usar linha com divisoria nem inset.

#### Scenario: Lista no celular

- **GIVEN** viewport 360 px
- **WHEN** lista de organizacoes, auditoria ou notificacoes renderiza
- **THEN** cada item e um cartao separado, sem divisoria entre itens

### Requirement: Botao outline legivel nos dois temas

Botao outline SHALL usar tokens `outline-text` e `outline-border`. No escuro texto MUST ter contraste >= 4.5:1 e borda >= 3:1 contra o fundo da pagina. Hover, foco e desabilitado MUST seguir o mesmo token. Claro MUST NOT regredir. Tela MUST NOT corrigir outline por conta propria.

#### Scenario: Outline no escuro

- **GIVEN** tema escuro
- **WHEN** ficha mostra botao outline
- **THEN** texto >= 4.5:1 e borda >= 3:1; `tools/contrast.mjs` passa

### Requirement: Abas

Componente `app-tabs` SHALL expor `role=tablist`, `tab` e `tabpanel`, setas, Home e End, e tabindex itinerante. Aba SHALL aceitar indicador de erro com texto para leitor de tela. Em 360 px abas MUST caber sem cortar rotulo. Alvo de toque MUST ter >= 44 px. Painel inativo MUST ficar no DOM, oculto.

#### Scenario: Teclado

- **GIVEN** foco na aba ativa
- **WHEN** usuario aperta seta direita
- **THEN** foco e selecao vao para a proxima aba

### Requirement: Formulario longo ou agrupado em abas

Formulario extenso ou com grupos de campos SHALL distribuir grupos em abas. Salvar MUST ser unico para o formulario inteiro. Erro de validacao em aba oculta MUST sinalizar a aba e levar foco ao primeiro campo invalido, abrindo a aba.

#### Scenario: Erro em aba oculta

- **GIVEN** aba "Endereco" aberta e CEP invalido
- **WHEN** usuario salva com nome vazio
- **THEN** aba "Dados pessoais" abre, nome recebe foco, abas com erro mostram indicador

### Requirement: Menu de contato

Contato telefonico SHALL ser link com sublinhado que abre menu. Toque: action sheet com Ligar e Enviar WhatsApp. Desktop: menu ancorado logo abaixo do link, alinhado a esquerda dele, com Ligar, Enviar WhatsApp e Copiar numero; deteccao de colisao MUST manter menu inteiro dentro da viewport (desloca para esquerda, vira para cima perto do rodape); Esc fecha e devolve foco. Itens MUST ter >= 44 px no toque.

#### Scenario: Desktop copia numero

- **GIVEN** viewport 1280 px e ficha aberta
- **WHEN** usuario abre o menu do celular e escolhe Copiar numero
- **THEN** numero vai para a area de transferencia e menu fecha

#### Scenario: Menu nunca sai da viewport

- **WHEN** usuario abre o menu do celular no desktop em 1280 ou 1024 px
- **THEN** menu aparece logo abaixo do link, alinhado a esquerda dele
- **AND** caixa do menu fica inteira dentro da viewport, sem texto cortado

### Requirement: Roda de horario

`app-time-wheel` SHALL mostrar duas colunas (hora, minuto) com `scroll-snap`, item >= 44 px, 3 linhas visiveis. Cada coluna SHALL ser `role=listbox` com `role=option` e `aria-selected`. Setas cima/baixo, Home, End, PageUp e PageDown MUST mover a seleção. Componente MUST receber so horarios livres, MUST listar so horas com algum minuto livre e, para a hora escolhida, so os minutos livres. Horario indisponivel MUST NOT existir na roda, logo MUST NOT ser emitido.

#### Scenario: Teclado so passa por livres

- **GIVEN** livres 09:00 e 09:30, 09:15 ocupado, foco no minuto 00
- **WHEN** usuario aperta seta para baixo
- **THEN** seleção vai a 30, nunca a 15

### Requirement: Controle segmentado

`app-segmented` SHALL ser `radiogroup` de 2 a 4 opcoes exclusivas, setas movem, alvo >= 44 px, estado ativo por cor e peso, nao so cor.

#### Scenario: Troca de visao

- **GIVEN** Dia selecionado
- **WHEN** usuario aperta seta direita
- **THEN** Semana fica selecionada e `aria-checked=true`

### Requirement: Select e checkbox do DS

Formulario MUST NOT usar `select` ou `input type=checkbox` nativo. `ion-select` em `app-field` e `ion-checkbox` SHALL usar tokens do DS, rotulo visivel, alvo >= 44 px e foco visivel.

#### Scenario: Servico

- **GIVEN** Nova consulta aberta
- **WHEN** usuario toca em Serviço
- **THEN** lista DS abre com serviços da unidade

### Requirement: Barra de acao fixa

`app-action-bar` SHALL ficar fixa no rodape da tela acima da barra de abas, com safe-area e botoes >= 44 px. Acao destrutiva MUST NOT ser a primaria.

#### Scenario: Consulta no 360

- **GIVEN** viewport 360 px
- **WHEN** consulta abre
- **THEN** barra de acao visivel sem rolar, acima da barra de abas

### Requirement: Barra inferior

Barra de abas SHALL dar largura igual a cada aba, rotulo com respiro lateral, alvo >= 44 px, safe-area inferior. Ativo SHALL ter barra de 2 px no topo da aba, cor accent e peso 600. MUST NOT usar caixa de fundo apertada.

#### Scenario: Tres abas

- **GIVEN** 360 px e 3 abas
- **WHEN** shell renderiza
- **THEN** abas medem o mesmo largura e rotulo nao toca a borda

### Requirement: Respiro de botao e pagina

Botao com icone e rotulo SHALL usar `--app-button-icon-gap`. Cabecalho de pagina em >= 992 px SHALL ter `padding-top` de `--app-space-6`.

#### Scenario: Expediente

- **GIVEN** desktop 1280 px
- **WHEN** Minha agenda renderiza
- **THEN** icone e texto de Expediente separados por 8 px

### Requirement: Linha de controles mobile ocupa largura

Em viewport < 576 px, linha de controles (navegacao, segmented, acoes de topo) SHALL ocupar largura toda: extremos nas bordas, controle central flex 1, segmented com partes iguais. Select SHALL mostrar chevron encostado a direita.

#### Scenario: Navegacao de data em 360

- **WHEN** usuario abre agenda em 360 px
- **THEN** botao anterior encosta na borda esquerda, proximo na direita, Hoje ocupa o meio

#### Scenario: Chevron do select

- **WHEN** select mostra valor curto
- **THEN** chevron fica na borda direita da caixa, nao colado no texto

### Requirement: Campo de horario por breakpoint

Escolha de horario livre SHALL usar roleta (`app-time-wheel`) abaixo de 992 px e campo HH:mm digitavel com lista de horarios livres (`app-time-input`) a partir de 992 px (D-64). Ambos SHALL aceitar so horario livre da mesma lista.

#### Scenario: Desktop digita horario livre

- **WHEN** usuario em 1280 px digita 0930 e 09:30 esta livre
- **THEN** campo mostra 09:30 e horario fica escolhido

#### Scenario: Desktop digita horario ocupado

- **WHEN** usuario digita horario fora da lista
- **THEN** campo mostra erro "Horário indisponível" e escolha anterior fica

#### Scenario: Celular usa roleta

- **WHEN** usuario abre escolha de horario em 360 px
- **THEN** ve roleta de hora e minuto, sem campo digitavel

### Requirement: Acoes de formulario acima da tab bar

Formulario com acao principal em viewport < 992 px SHALL fixar acoes em barra inferior acima da tab bar, respeitando safe-area.

#### Scenario: Nova consulta em 360

- **WHEN** usuario abre Nova consulta em 360 px
- **THEN** Marcar consulta e Cancelar ficam visiveis inteiros acima da tab bar

### Requirement: Barra de acoes final

Acao final de pagina de detalhe SHALL ficar em `app-action-bar`. Abaixo de `lg` a barra SHALL ficar fixa embaixo, largura toda, botoes com mesma largura (flex 1). Em `lg`+ SHALL alinhar a direita com botoes na largura do texto. Primaria SHALL ser o ultimo botao (direita); secundaria ou destrutiva a esquerda. Acao de navegacao (abrir outra tela) MUST NOT ficar na barra; SHALL ser link no card.

#### Scenario: Pedido LGPD em 360

- **WHEN** secretaria abre pedido aberto em 360 px
- **THEN** Recusar pedido e Concluir pedido ficam lado a lado, mesma largura, fixos embaixo

#### Scenario: Pedido LGPD em 1280

- **WHEN** secretaria abre pedido aberto em 1280 px
- **THEN** barra alinha a direita com Recusar antes de Concluir e Abrir ficha do paciente fica como link no card
