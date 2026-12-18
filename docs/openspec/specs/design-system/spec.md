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

Raio SHALL ser 8 px em controle, 12 px em cartao e popover, 16 px so no topo de folha e modal. Pilula SHALL existir so em badge, contador e avatar. Sombra SHALL existir so em camada flutuante. Gradiente decorativo, sombra colorida e cartao aninhado MUST NOT existir.

#### Scenario: Cartao na lista

- **WHEN** lista de unidades renderiza cartoes
- **THEN** cartao tem borda 1 px, raio 12 px e nenhuma sombra

### Requirement: Campo com rotulo flutuante

Campo SHALL ser contornado, 52 px de altura, texto 16 px, com rotulo dentro que sobe para a borda em 250 ms no foco ou com valor. Rotulo SHALL ser `label` associado; com valor MUST NOT voltar para dentro. Erro SHALL aparecer abaixo com icone e texto.

#### Scenario: Foco em campo vazio

- **GIVEN** campo "Nome" vazio
- **WHEN** usuario foca o campo
- **THEN** rotulo sobe para a borda e leitor de tela anuncia "Nome"

### Requirement: Movimento e carregamento

Transicao SHALL durar 200-300 ms com ease-out. Carregamento de dado SHALL mostrar skeleton sem brilho no formato do conteudo. Com `prefers-reduced-motion`, duracao SHALL ser 0.

#### Scenario: Lista carregando

- **WHEN** lista de unidades aguarda a API
- **THEN** skeleton estatico com o formato dos itens aparece no lugar

### Requirement: Navegacao estilizada

Abaixo de `lg` (D-64) SHALL existir bottom bar e nenhuma barra de navegacao no topo da tela raiz; titulo grande fica no conteudo. Em `lg`+ SHALL existir menu lateral e barra superior lisa. Item ativo SHALL ter fundo tom suave da marca, raio 8 px e texto/icone na cor da marca.

#### Scenario: Celular na tela raiz

- **GIVEN** viewport 360 px
- **WHEN** admin abre Unidades
- **THEN** titulo grande "Unidades" no conteudo, bottom bar com Unidades ativo, sem toolbar no topo

### Requirement: Vitrine e verificacao

Rota `/design` SHALL listar todos os componentes base nos dois temas, so fora de producao. Jornada Playwright e vitrine SHALL passar no axe (WCAG 2.2 AA) na CI.

#### Scenario: Violacao de contraste

- **GIVEN** componente com contraste abaixo de 4,5:1
- **WHEN** CI roda Playwright com axe
- **THEN** CI falha
