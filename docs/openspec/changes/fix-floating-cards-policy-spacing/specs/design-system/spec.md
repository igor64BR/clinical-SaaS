## ADDED Requirements

### Requirement: Cartao sempre flutuante

Todo cartao do app (item de lista, painel, resumo, opcao selecionavel, bloco de detalhe) SHALL ser cartao flutuante: `surface-raised`, raio `--app-radius-lg`, sombra `--app-shadow-floating`, sem borda cinza. Cartao flat (borda 1 px cinza, fundo cinza, sem sombra) MUST NOT existir. Controle de formulario (input, select, textarea, segmented, chip de horario) SHALL manter borda. Teste automatizado SHALL falhar se cartao flat entrar no codigo.

#### Scenario: Minhas consultas em 360

- **WHEN** paciente abre Minhas consultas em 360 px
- **THEN** cada consulta, todo status, e cartao flutuante com 12 px entre cartoes

#### Scenario: Cartao flat novo

- **GIVEN** regra CSS com borda 1 px cinza e raio de cartao sem sombra
- **WHEN** roda `npm test`
- **THEN** teste `no-flat-card` falha apontando arquivo e seletor

### Requirement: Espacamento de formulario em grupos

Formulario em grupos SHALL usar tokens: 24 px (`--app-space-5`) entre grupos e entre alerta e primeiro grupo, 8 px (`--app-space-2`) do rotulo do grupo ao controle, 12 px entre opcoes. Opcao de radio com descricao SHALL ser cartao flutuante; selecionada SHALL ter anel accent 2 px. Acao final SHALL ficar em `app-action-bar`.

#### Scenario: Politica de agenda em 1280

- **WHEN** admin salva a politica em 1280 px
- **THEN** alerta, grupo Consulta marcada pelo paciente e antecedencia ficam separados por 24 px e Salvar fica na barra de acoes a direita

#### Scenario: Politica de agenda em 360

- **WHEN** admin abre a politica em 360 px
- **THEN** opcoes sao cartoes flutuantes e Salvar fica fixo embaixo, largura toda
