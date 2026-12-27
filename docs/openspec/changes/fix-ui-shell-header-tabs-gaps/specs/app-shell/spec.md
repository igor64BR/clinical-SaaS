## MODIFIED Requirements

### Requirement: Nome da organizacao truncado no header

Header SHALL mostrar nome da organizacao em uma linha, com reticencias quando nao cabe. Nome MUST ter largura minima legivel (`min(6rem, 30%)`); seletor de unidade SHALL encolher com reticencias antes de esmagar o nome. Nome completo SHALL ficar no texto do elemento (truncagem so visual, leitor de tela le inteiro) e em `title`.

#### Scenario: Nome longo em 360 px

- **WHEN** organizacao tem nome maior que o espaco do header em 360 px
- **THEN** nome aparece em uma linha com reticencias, mostra ao menos 6rem, e nome completo fica no rotulo acessivel

#### Scenario: Unidade com nome longo

- **GIVEN** 360 px e unidade "Unidade Cariacica"
- **WHEN** shell renderiza
- **THEN** header fica em uma linha; seletor de unidade trunca com reticencias se faltar espaco
