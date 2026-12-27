## ADDED Requirements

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
