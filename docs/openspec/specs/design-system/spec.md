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

`app-date-time-picker` SHALL mostrar calendario mensal e grade de horarios 24 h com numero tabular. Horario SHALL ter estados livre, ocupado, selecionado e bloqueado, nunca so por cor. Calendario SHALL navegar por teclado (setas, Home/End, PageUp/PageDown). No toque SHALL abrir em folha; no desktop, em popover.

#### Scenario: Horario ocupado

- **GIVEN** horario 14:00 ocupado
- **WHEN** grade renderiza
- **THEN** 14:00 aparece desativado, com texto "ocupado" acessivel, e nao pode ser escolhido

### Requirement: Item de lista em cartao

Todo item de lista SHALL ser cartao igual ao item de Pacientes: superficie `surface-raised`, raio `--app-radius-lg`, sombra `--app-shadow-floating`, 12 px entre cartoes. Lista MUST NOT usar linha com divisoria nem inset.

#### Scenario: Lista no celular

- **GIVEN** viewport 360 px
- **WHEN** lista de organizacoes, auditoria ou notificacoes renderiza
- **THEN** cada item e um cartao separado, sem divisoria entre itens
