## ADDED Requirements

### Requirement: Login centralizado com fundo

Tela de login SHALL centralizar o card do formulario na vertical e na horizontal, em 360 px e em 1280 px. Fundo SHALL ser imagem propria (SVG local, sem hotlink), com variante clara e escura. Formulario MUST ficar sobre superficie opaca, sem depender da imagem para contraste.

#### Scenario: Centralizado nos dois tamanhos

- **WHEN** usuario abre `/entrar` em 360 px ou 1280 px
- **THEN** card fica no meio da altura; fundo aparece nas margens

#### Scenario: Tema escuro

- **GIVEN** tema escuro ativo
- **WHEN** usuario abre `/entrar`
- **THEN** fundo usa variante escura; texto do card segue com contraste AA
