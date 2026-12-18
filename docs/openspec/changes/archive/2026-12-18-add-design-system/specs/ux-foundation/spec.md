## MODIFIED Requirements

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
