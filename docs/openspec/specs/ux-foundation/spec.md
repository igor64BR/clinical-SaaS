# ux-foundation Specification

## Purpose

Base de UX do MVP: artefatos em docs/ux, wireframes em docs/wireframes, navegacao por papel, contraste AA e tema claro/escuro. Toda tela real cita o ID do wireframe.

## Requirements

### Requirement: Artefatos de UX versionados

`docs/ux/` SHALL conter personas, jornadas, arquitetura de informacao, wireframes e design system. Toda tela SHALL ter ID `W-<area>-<nn>`. Change de tela futura MUST citar o ID da tela que implementa.

#### Scenario: Rastreio jornada -> wireframe

- **GIVEN** jornada em `docs/ux/jornadas.md` cita tela `W-AGE-01`
- **WHEN** revisor abre `docs/ux/wireframes.md`
- **THEN** existe secao `W-AGE-01` com layout 360 px

### Requirement: Navegacao por papel

Abaixo de 992 px o app SHALL usar `ion-tabs` com no maximo 5 abas. A partir de 992 px SHALL usar `ion-split-pane` com menu lateral. Destinos MUST vir do papel ativo na unidade ativa.

#### Scenario: Secretario nao ve destino clinico

- **GIVEN** usuario so com papel secretario na unidade ativa
- **WHEN** menu ou tabs sao montados
- **THEN** nenhum item leva a prontuario, anamnese, evolucao ou odontograma

#### Scenario: Admin que tambem e clinico

- **GIVEN** usuario admin e clinico na unidade ativa
- **WHEN** menu e montado
- **THEN** destinos clinicos aparecem
- **AND** acesso usa o papel clinico e e auditado

#### Scenario: Troca de unidade

- **GIVEN** usuario clinico na unidade A e secretario na unidade B
- **WHEN** troca unidade ativa para B
- **THEN** destinos clinicos somem

### Requirement: Contraste e alvo de toque

Todo par texto/fundo do design system MUST ter contraste >= 4,5:1. Borda de controle e icone informativo MUST ter >= 3:1. Alvo de toque MUST ter >= 44 x 44 px.

#### Scenario: Nova cor

- **WHEN** token de cor entra ou muda em `docs/ux/design-system.md`
- **THEN** tabela de contraste e recalculada nos temas claro e escuro
- **AND** par abaixo do minimo bloqueia a mudanca

### Requirement: Tema claro e escuro

App SHALL seguir a preferencia de cor do sistema. Usuario SHALL escolher `sistema`, `claro` ou `escuro` nas configuracoes. Escolha manual MUST sobrescrever o sistema e persistir por usuario. Claro e escuro SHALL ter paridade: todo componente base e toda tela verificados nos dois temas, com contraste por par registrado em `docs/ux/design-system.md`.

#### Scenario: Padrao

- **GIVEN** usuario sem escolha salva e sistema em modo escuro
- **WHEN** app abre
- **THEN** tema escuro e aplicado

#### Scenario: Escolha manual

- **GIVEN** usuario escolheu `claro`
- **WHEN** sistema muda para escuro
- **THEN** app segue claro

#### Scenario: Paridade de componente novo

- **GIVEN** componente base adicionado
- **WHEN** vitrine e capturada
- **THEN** existe captura no tema claro e no escuro, ambas sem violacao do axe
