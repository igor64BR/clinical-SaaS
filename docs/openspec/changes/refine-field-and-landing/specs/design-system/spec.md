## MODIFIED Requirements

### Requirement: Campo com rotulo flutuante

Campo SHALL ser outlined: borda 1 px `border-strong` em toda volta, altura `--app-control-height`, texto 16 px no toque. Rotulo `label` SHALL ficar dentro da caixa quando vazio e sem foco; com foco ou valor SHALL subir para borda superior em 12 px, cortando borda. Rotulo MUST NOT sumir nem virar placeholder. Campo SHALL suportar ajuda, erro com icone e texto, marcador de obrigatorio e so-leitura. CPF, telefone e CEP SHALL usar mascara e teclado numerico. Movimento do rotulo MUST respeitar `prefers-reduced-motion`.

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
