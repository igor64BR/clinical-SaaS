## ADDED Requirements

### Requirement: Nome da organizacao truncado no header

Header SHALL mostrar nome da organizacao em uma linha, com reticencias quando nao cabe, sem empurrar seletor de unidade.

#### Scenario: Nome longo em 360 px

- **WHEN** organizacao tem nome maior que o espaco do header em 360 px
- **THEN** nome aparece em uma linha com reticencias e nome completo fica no rotulo acessivel
